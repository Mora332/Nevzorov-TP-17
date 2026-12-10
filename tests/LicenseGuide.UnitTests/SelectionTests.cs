using LicenseGuide.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LicenseGuide.UnitTests;

[TestClass]
public sealed class SelectionTests
{
    private readonly LicenseSelectionService service = new();

    [TestMethod]
    public void NoRequirementsReturnsEntireCatalog()
    {
        var result = service.Find(false, false, false);

        CollectionAssert.AreEqual(
            new[] { "MIT", "Apache-2.0", "GPL-3.0-only" },
            result.Select(option => option.Id).ToArray());
    }

    [TestMethod]
    public void ClosedDistributionExcludesStrongCopyleft()
    {
        var result = service.Find(true, true, true);

        CollectionAssert.AreEqual(
            new[] { "MIT", "Apache-2.0" },
            result.Select(option => option.Id).ToArray());
    }

    [TestMethod]
    public void ClosedSourceWithoutModificationStillExcludesGpl()
    {
        var result = service.Find(false, false, true);

        CollectionAssert.AreEqual(
            new[] { "MIT", "Apache-2.0" },
            result.Select(option => option.Id).ToArray());
    }

    [TestMethod]
    public void CommercialUseDoesNotChangeCatalogBecauseAllOptionsAllowIt()
    {
        var result = service.Find(true, false, false);

        CollectionAssert.AreEqual(
            new[] { "MIT", "Apache-2.0", "GPL-3.0-only" },
            result.Select(option => option.Id).ToArray());
    }

    [TestMethod]
    [DataRow(false, false, false, 3, DisplayName = "Без условий — весь каталог")]
    [DataRow(true, false, false, 3, DisplayName = "Только коммерческое использование")]
    [DataRow(false, true, false, 3, DisplayName = "Только изменение кода")]
    [DataRow(false, false, true, 2, DisplayName = "Только закрытый исходный код")]
    [DataRow(true, true, true, 2, DisplayName = "Все условия одновременно")]
    public void FindsExpectedNumberOfLicenses(
        bool commercial,
        bool modify,
        bool closedSource,
        int expectedCount)
    {
        var result = service.Find(commercial, modify, closedSource);

        Assert.AreEqual(expectedCount, result.Count);
    }

    [TestMethod]
    public async Task GetTextReturnsTextFromSource()
    {
        var source = new FakeLicenseTextSource((id, _) => Task.FromResult("text:" + id));
        var selection = new LicenseSelectionService(source);

        var text = await selection.GetTextAsync("MIT");

        Assert.AreEqual("text:MIT", text);
        CollectionAssert.AreEqual(new[] { "MIT" }, source.RequestedIds);
    }

    [TestMethod]
    public async Task GetTextRejectsUnknownIdWithoutCallingSource()
    {
        var source = new FakeLicenseTextSource((_, _) => Task.FromResult("unexpected"));
        var selection = new LicenseSelectionService(source);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() => selection.GetTextAsync("UNKNOWN"));

        Assert.AreEqual(0, source.RequestedIds.Count);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "null")]
    [DataRow("", DisplayName = "пустая строка")]
    [DataRow("   ", DisplayName = "пробелы")]
    public async Task GetTextRejectsEmptyId(string? id)
    {
        var source = new FakeLicenseTextSource((_, _) => Task.FromResult("unexpected"));
        var selection = new LicenseSelectionService(source);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() => selection.GetTextAsync(id!));

        Assert.AreEqual(0, source.RequestedIds.Count);
    }

    [TestMethod]
    public async Task GetTextPropagatesSourceFailure()
    {
        var source = new FakeLicenseTextSource((_, _) =>
            Task.FromException<string>(new IOException("FTP is unavailable")));
        var selection = new LicenseSelectionService(source);

        var exception = await Assert.ThrowsExceptionAsync<IOException>(() => selection.GetTextAsync("MIT"));

        Assert.AreEqual("FTP is unavailable", exception.Message);
    }

    [TestMethod]
    public async Task GetTextWithoutConfiguredSourceIsRejected()
    {
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => service.GetTextAsync("MIT"));
    }

    [TestMethod]
    public async Task GetTextPassesCancellationTokenToSource()
    {
        using var cancellation = new CancellationTokenSource();
        var source = new FakeLicenseTextSource((_, token) =>
        {
            Assert.AreEqual(cancellation.Token, token);
            return Task.FromResult("ok");
        });
        var selection = new LicenseSelectionService(source);

        var text = await selection.GetTextAsync("Apache-2.0", cancellation.Token);

        Assert.AreEqual("ok", text);
    }
}
