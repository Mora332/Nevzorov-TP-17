using LicenseGuide.Core;

namespace LicenseGuide.UnitTests;

/// <summary>
/// Тестовый двойник источника текстов: подменяет FTP и позволяет проверить,
/// какие идентификаторы были запрошены.
/// </summary>
internal sealed class FakeLicenseTextSource(Func<string, CancellationToken, Task<string>> handler)
    : ILicenseTextSource
{
    public List<string> RequestedIds { get; } = [];

    public Task<string> GetTextAsync(string id, CancellationToken cancellationToken = default)
    {
        RequestedIds.Add(id);
        return handler(id, cancellationToken);
    }
}
