// Generated design contracts. Concrete method bodies belong to the implementation.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LicenseGuide.Design;

public sealed record LicenseOption(
    string Id,
    string Name,
    bool AllowsCommercial,
    bool AllowsModification,
    bool AllowsClosedSource);

public interface ILicenseTextSource
{
    Task<string> GetTextAsync(string id, CancellationToken cancellationToken);
}

public class FtpLicenseTextSource : ILicenseTextSource
{
    public FtpLicenseTextSource(Uri baseUri) { }
    public Task<string> GetTextAsync(string id, CancellationToken cancellationToken) => throw new NotImplementedException();
}

public class LicenseSelectionService
{
    public LicenseSelectionService() { }
    public LicenseSelectionService(ILicenseTextSource textSource) { }
    public IReadOnlyList<LicenseOption> Find(bool commercial, bool modify, bool closedSource) => throw new NotImplementedException();
    public Task<string> GetTextAsync(string id, CancellationToken cancellationToken) => throw new NotImplementedException();
}

public class LicenseEndpoint
{
    public LicenseEndpoint(LicenseSelectionService service) { }
    public Task<string> GetTextAsync(string id, CancellationToken cancellationToken) => throw new NotImplementedException();
}
