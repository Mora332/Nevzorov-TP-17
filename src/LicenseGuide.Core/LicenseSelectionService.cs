namespace LicenseGuide.Core;

/// <summary>
/// Модуль подбора лицензий: фильтрация каталога по условиям проекта
/// и получение текста выбранной лицензии из внешнего источника.
/// </summary>
public sealed class LicenseSelectionService
{
    private readonly ILicenseTextSource? textSource;

    public LicenseSelectionService()
    {
    }

    public LicenseSelectionService(ILicenseTextSource textSource)
    {
        this.textSource = textSource ?? throw new ArgumentNullException(nameof(textSource));
    }

    /// <summary>
    /// Возвращает лицензии, которые удовлетворяют всем выбранным условиям.
    /// Неотмеченное условие не ограничивает выбор.
    /// </summary>
    public IReadOnlyList<LicenseOption> Find(bool commercial, bool modify, bool closedSource)
    {
        return LicenseCatalog.All
            .Where(option => (!commercial || option.AllowsCommercial)
                && (!modify || option.AllowsModification)
                && (!closedSource || option.AllowsClosedSource))
            .ToArray();
    }

    /// <summary>
    /// Загружает текст лицензии. Идентификатор предварительно проверяется по каталогу,
    /// чтобы через API нельзя было запросить произвольный файл.
    /// </summary>
    public async Task<string> GetTextAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id)
            || !LicenseCatalog.All.Any(option => string.Equals(option.Id, id, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"Лицензия '{id}' отсутствует в каталоге.", nameof(id));
        }

        if (textSource is null)
        {
            throw new InvalidOperationException("Источник текстов лицензий не настроен.");
        }

        return await textSource.GetTextAsync(id, cancellationToken).ConfigureAwait(false);
    }
}
