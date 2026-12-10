namespace LicenseGuide.Core;

/// <summary>
/// Каталог лицензий, доступных для подбора. Порядок элементов задаёт порядок выдачи.
/// </summary>
public static class LicenseCatalog
{
    public static IReadOnlyList<LicenseOption> All { get; } =
    [
        new("MIT", "MIT License", AllowsCommercial: true, AllowsModification: true, AllowsClosedSource: true),
        new("Apache-2.0", "Apache License 2.0", AllowsCommercial: true, AllowsModification: true, AllowsClosedSource: true),
        new("GPL-3.0-only", "GNU General Public License v3.0 only", AllowsCommercial: true, AllowsModification: true, AllowsClosedSource: false)
    ];
}
