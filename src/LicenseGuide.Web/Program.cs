using LicenseGuide.Core;

var builder = WebApplication.CreateBuilder(args);
var ftpBase = builder.Configuration["LICENSEGUIDE_FTP_BASE_URI"];
bool demoMode = string.IsNullOrWhiteSpace(ftpBase);
ILicenseTextSource source = demoMode
    ? new DemoTextSource(Path.Combine(AppContext.BaseDirectory, "DemoTexts"))
    : new FtpLicenseTextSource(new Uri(ftpBase!, UriKind.Absolute));
builder.Services.AddSingleton(new LicenseSelectionService(source));

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/source", () => Results.Ok(new { mode = demoMode ? "demo" : "ftp" }));
app.MapGet("/api/licenses", (LicenseSelectionService service,
    bool commercial = false, bool modify = false, bool closedSource = false) =>
    Results.Ok(service.Find(commercial, modify, closedSource)));

app.MapGet("/api/licenses/{id}/text", async (string id, LicenseSelectionService service,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Text(await service.GetTextAsync(id, cancellationToken), "text/plain; charset=utf-8");
    }
    catch (ArgumentException)
    {
        return Results.NotFound();
    }
    catch (IOException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

internal sealed class DemoTextSource(string directory) : ILicenseTextSource
{
    public Task<string> GetTextAsync(string id, CancellationToken cancellationToken = default) =>
        File.ReadAllTextAsync(Path.Combine(directory, id + ".txt"), cancellationToken);
}
