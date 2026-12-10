using System.Net;
using System.Text;

namespace LicenseGuide.Core;

/// <summary>
/// Адаптер внешнего FTP-каталога: файлы текстов лицензий имеют имя <c>&lt;id&gt;.txt</c>.
/// </summary>
public sealed class FtpLicenseTextSource : ILicenseTextSource
{
    private const int TimeoutMilliseconds = 15_000;
    private readonly Uri baseUri;

    public FtpLicenseTextSource(Uri baseUri)
    {
        ArgumentNullException.ThrowIfNull(baseUri);
        if (!baseUri.IsAbsoluteUri || !string.Equals(baseUri.Scheme, Uri.UriSchemeFtp, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Адрес FTP-каталога должен быть абсолютным URI схемы ftp.", nameof(baseUri));
        }

        this.baseUri = baseUri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
            ? baseUri
            : new Uri(baseUri.AbsoluteUri + "/", UriKind.Absolute);
    }

    public async Task<string> GetTextAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        var fileUri = new Uri(baseUri, Uri.EscapeDataString(id) + ".txt");
#pragma warning disable SYSLIB0014 // FTP-запросы: WebRequest является устаревшим API, но поддерживается на Windows.
        var request = (FtpWebRequest)WebRequest.Create(fileUri);
#pragma warning restore SYSLIB0014
        request.Method = WebRequestMethods.Ftp.DownloadFile;
        request.UseBinary = true;
        request.UsePassive = true;
        request.Proxy = null;
        request.Timeout = TimeoutMilliseconds;
        request.ReadWriteTimeout = TimeoutMilliseconds;

        if (!string.IsNullOrEmpty(baseUri.UserInfo))
        {
            var parts = baseUri.UserInfo.Split(':', 2);
            request.Credentials = new NetworkCredential(
                Uri.UnescapeDataString(parts[0]),
                parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty);
        }

        try
        {
            using var response = (FtpWebResponse)await request.GetResponseAsync().ConfigureAwait(false);
            using var stream = response.GetResponseStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (WebException exception)
        {
            throw new IOException($"Не удалось загрузить текст лицензии '{id}' с FTP-сервера.", exception);
        }
    }
}
