namespace LicenseGuide.Core;

public interface ILicenseTextSource
{
    Task<string> GetTextAsync(string id, CancellationToken cancellationToken = default);
}
