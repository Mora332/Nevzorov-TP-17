using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static Microsoft.Playwright.Assertions;

namespace LicenseGuide.UiTests;

/// <summary>
/// Системные GUI-тесты веб-интерфейса. Приложение запускается как отдельный процесс
/// в демонстрационном режиме (без FTP), а действия выполняются в браузере Edge.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LicenseGuideUiTests
{
    private static Process? application;
    private static string baseUrl = string.Empty;
    private static string evidenceDirectory = string.Empty;
    private static IPlaywright? playwright;
    private static IBrowser? browser;
    private static IPage? page;

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        InitializeAsync().GetAwaiter().GetResult();
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        ShutdownAsync().GetAwaiter().GetResult();
    }

    [TestInitialize]
    public async Task TestInitialize()
    {
        await page!.GotoAsync(baseUrl, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#source-mode')?.textContent.includes('Демонстрационный режим')");
    }

    [TestCleanup]
    public async Task TestCleanup()
    {
        if (TestContext.CurrentTestOutcome != UnitTestOutcome.Passed)
        {
            await SaveScreenshotAsync($"failure-{TestContext.TestName}.png");
        }
    }

    [TestMethod]
    public async Task PageLoadsInDemoMode()
    {
        StringAssert.Contains(await page!.TitleAsync(), "Подбор лицензий");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Подбор лицензий" }))
            .ToBeVisibleAsync();
        await Expect(page.Locator("#source-mode")).ToContainTextAsync("Демонстрационный режим");

        await SaveScreenshotAsync("01-main-page.png");
    }

    [TestMethod]
    public async Task NoCriteriaShowsEntireCatalog()
    {
        await SubmitAsync();

        await Expect(page!.Locator("#status")).ToHaveTextAsync("Найдено лицензий: 3");
        var ids = await ReadResultIdsAsync();
        CollectionAssert.AreEqual(new[] { "MIT", "Apache-2.0", "GPL-3.0-only" }, ids);

        await SaveScreenshotAsync("02-results-all.png");
    }

    [TestMethod]
    public async Task ClosedSourceFilterExcludesGpl()
    {
        await page!.Locator("#closedSource").CheckAsync();
        await SubmitAsync();

        await Expect(page.Locator("#status")).ToHaveTextAsync("Найдено лицензий: 2");
        var ids = await ReadResultIdsAsync();
        CollectionAssert.AreEqual(new[] { "MIT", "Apache-2.0" }, ids);

        await SaveScreenshotAsync("03-results-filtered.png");
    }

    [TestMethod]
    public async Task AllProjectConditionsKeepOnlyPermissiveLicenses()
    {
        await page!.Locator("#commercial").CheckAsync();
        await page.Locator("#modify").CheckAsync();
        await page.Locator("#closedSource").CheckAsync();
        await SubmitAsync();

        await Expect(page.Locator("#status")).ToHaveTextAsync("Найдено лицензий: 2");
        var ids = await ReadResultIdsAsync();
        CollectionAssert.AreEqual(new[] { "MIT", "Apache-2.0" }, ids);

        await SaveScreenshotAsync("04-results-all-conditions.png");
    }

    [TestMethod]
    public async Task LicenseTextOpensAndBackReturnsToResults()
    {
        await SubmitAsync();
        await page!.GetByRole(AriaRole.Button, new() { Name = "Открыть текст MIT" }).ClickAsync();

        await Expect(page.Locator("#license-heading")).ToHaveTextAsync("MIT License");
        await Expect(page.Locator("#origin")).ToContainTextAsync("Локальная копия");
        await Expect(page.Locator("#license-text")).ToBeVisibleAsync();
        await Expect(page.Locator("#license-text")).ToContainTextAsync("MIT License");

        await SaveScreenshotAsync("05-license-text.png");

        await page.Locator("#back").ClickAsync();
        await Expect(page.Locator("#selection")).ToBeVisibleAsync();
        await Expect(page.Locator("#detail")).ToBeHiddenAsync();
        await Expect(page.Locator("#status")).ToHaveTextAsync("Найдено лицензий: 3");
    }

    [TestMethod]
    public async Task TextLoadFailureShowsIssueAndRetry()
    {
        await page!.RouteAsync("**/api/licenses/MIT/text", route => route.FulfillAsync(new RouteFulfillOptions
        {
            Status = 503,
            ContentType = "text/plain; charset=utf-8",
            Body = "FTP is unavailable"
        }));

        await SubmitAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Открыть текст MIT" }).ClickAsync();

        await Expect(page.Locator("#issue")).ToBeVisibleAsync();
        await Expect(page.Locator("#issue")).ToContainTextAsync("Источник текста недоступен");
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Повторить загрузку" }))
            .ToBeVisibleAsync();

        await SaveScreenshotAsync("06-error-retry.png");
        await page.UnrouteAsync("**/api/licenses/MIT/text");
    }

    [TestMethod]
    public async Task UnknownLicenseTextRequestReturnsNotFound()
    {
        var response = await page!.APIRequest.GetAsync(baseUrl + "/api/licenses/UNKNOWN/text");

        Assert.AreEqual((int)HttpStatusCode.NotFound, response.Status);
    }

    private static async Task SubmitAsync()
    {
        await page!.GetByRole(AriaRole.Button, new() { Name = "Подобрать лицензии" }).ClickAsync();
    }

    private static async Task<string[]> ReadResultIdsAsync()
    {
        return await page!.Locator("#results li").EvaluateAllAsync<string[]>(
            "items => items.map(item => item.dataset.license)");
    }

    private static async Task SaveScreenshotAsync(string fileName)
    {
        await page!.Locator("body").ScreenshotAsync(new LocatorScreenshotOptions
        {
            Path = Path.Combine(evidenceDirectory, fileName)
        });
    }

    private static async Task InitializeAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        evidenceDirectory = Path.Combine(repositoryRoot, "evidence", "ui");
        Directory.CreateDirectory(evidenceDirectory);

        var port = GetFreePort();
        baseUrl = $"http://127.0.0.1:{port}";
        application = StartApplication(repositoryRoot, baseUrl);
        _ = application.StandardOutput.ReadToEndAsync();
        _ = application.StandardError.ReadToEndAsync();

        await WaitForApplicationAsync(baseUrl);

        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Channel = "msedge",
            Headless = true
        });
        page = await browser.NewPageAsync(new BrowserNewPageOptions
        {
            ViewportSize = new ViewportSize { Width = 900, Height = 1000 },
            Locale = "ru-RU"
        });
        page.SetDefaultTimeout(15_000);
    }

    private static Process StartApplication(string repositoryRoot, string url)
    {
        var project = Path.Combine(repositoryRoot, "src", "LicenseGuide.Web", "LicenseGuide.Web.csproj");
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(project);
        startInfo.ArgumentList.Add("--configuration");
        startInfo.ArgumentList.Add("Release");
        startInfo.ArgumentList.Add("--no-launch-profile");
        startInfo.ArgumentList.Add("--");
        startInfo.ArgumentList.Add("--urls");
        startInfo.ArgumentList.Add(url);
        startInfo.Environment.Remove("LICENSEGUIDE_FTP_BASE_URI");
        startInfo.Environment["DOTNET_NOLOGO"] = "1";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        return Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить веб-приложение.");
    }

    private static async Task WaitForApplicationAsync(string url)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        for (var attempt = 0; attempt < 120; attempt++)
        {
            if (application?.HasExited == true)
            {
                throw new InvalidOperationException(
                    $"Веб-приложение завершилось с кодом {application.ExitCode}.");
            }

            try
            {
                using var response = await client.GetAsync(url + "/api/source");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Приложение ещё не начало принимать запросы.
            }
            catch (TaskCanceledException)
            {
                // Истёк короткий таймаут отдельной попытки.
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException($"Веб-приложение не ответило по адресу {url}.");
    }

    private static async Task ShutdownAsync()
    {
        if (browser is not null)
        {
            await browser.CloseAsync();
        }

        playwright?.Dispose();

        if (application is { HasExited: false })
        {
            application.Kill(entireProcessTree: true);
            await application.WaitForExitAsync();
        }

        application?.Dispose();
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Nevzorov-TP-17.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Не найден корень репозитория (Nevzorov-TP-17.sln).");
    }
}
