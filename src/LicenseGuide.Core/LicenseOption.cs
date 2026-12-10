namespace LicenseGuide.Core;

public sealed record LicenseOption(string Id, string Name, bool AllowsCommercial,
    bool AllowsModification, bool AllowsClosedSource);
