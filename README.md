# Nevzorov-TP-17

Лабораторные работы по дисциплине «Технология программирования», вариант 17.

**Тема варианта:** веб-ресурс для подбора лицензий свободных библиотек с учётом коммерческого использования, изменения исходного кода и распространения производной работы с закрытым исходным кодом. Тексты лицензий хранятся на внешнем FTP-сервере.

**Автор:** И. В. Невзоров, группа з-33-1, ТУСУР.

## Состав работ

| Работа | Тема | Отчёт |
|---|---|---|
| ЛР1 | Проектирование программного продукта (UML) | [DOCX](reports/ЛР1_Проектирование_UML.docx) · [PDF](reports/ЛР1_Проектирование_UML.pdf) |
| ЛР2 | Модульное тестирование | [DOCX](reports/ЛР2_Модульное_тестирование.docx) · [PDF](reports/ЛР2_Модульное_тестирование.pdf) |
| ЛР3 | QA-автоматизация системных тестов | [DOCX](reports/ЛР3_QA-автоматизация_системных_тестов.docx) · [PDF](reports/ЛР3_QA-автоматизация_системных_тестов.pdf) |

Нумерация дана по порядку в СДО; в методичке эти работы идут под номерами 1, 3 и 4. В ЛР2 и ЛР3 используется один и тот же модуль `LicenseSelectionService`, поэтому его поведение проверяется и напрямую модульными тестами, и через пользовательский интерфейс.

## Что делает приложение

LicenseGuide — веб-приложение на ASP.NET Core 9. Пользователь отмечает условия своего проекта, приложение фильтрует каталог лицензий и показывает подходящие варианты. Затем можно открыть полный текст лицензии.

Каталог учебной версии:

| Лицензия | Коммерческое использование | Изменение кода | Закрытый исходный код |
|---|:---:|:---:|:---:|
| MIT | да | да | да |
| Apache-2.0 | да | да | да |
| GPL-3.0-only | да | да | нет |

Основная логика:

- `LicenseSelectionService.Find(commercial, modify, closedSource)` — оставляет лицензии, которые разрешают все отмеченные условия;
- `LicenseSelectionService.GetTextAsync(id)` — проверяет идентификатор по каталогу и загружает текст через `ILicenseTextSource`;
- `FtpLicenseTextSource` — адаптер FTP-каталога, в котором тексты лежат в файлах `<id>.txt`;
- в демонстрационном режиме FTP заменяется локальными копиями из `DemoTexts`, интерфейс не меняется.

![Главная страница](evidence/ui/01-main-page.png)

## Структура репозитория

```text
Nevzorov-TP-17/
├── src/
│   ├── LicenseGuide.Core/        модуль подбора, каталог, FTP-адаптер
│   └── LicenseGuide.Web/         ASP.NET Core 9: HTTP API и веб-интерфейс
├── tests/
│   ├── LicenseGuide.UnitTests/   17 модульных тестов MSTest + тестовый двойник
│   └── LicenseGuide.UiTests/     7 системных GUI-тестов Playwright
├── design/
│   ├── diagrams/                 PlantUML-исходники и отрендеренные PNG
│   ├── model/                    JSON-модель и генератор кода, DDL и диаграммы
│   ├── generated/                сгенерированные C#-контракты и schema.sql
│   └── render_diagrams.py        рендеринг диаграмм через Kroki
├── evidence/
│   ├── unit/                     логи, TRX/HTML и скриншоты модульных тестов
│   └── ui/                       скриншоты интерфейса и результаты UI-тестов
├── reports/                      отчёты DOCX/PDF и скрипты их сборки
└── Nevzorov-TP-17.sln
```

## Требования

- .NET SDK 9.0 или новее;
- Microsoft Edge для UI-тестов (Playwright запускает установленный браузер через `channel=msedge`);
- Python 3.10+ — только для перегенерации диаграмм и отчётов;
- интернет — только для рендеринга PlantUML через Kroki.

## Сборка и запуск

```powershell
dotnet restore
dotnet build Nevzorov-TP-17.sln -c Release
dotnet run --project src/LicenseGuide.Web
```

Приложение откроется на адресе из консоли (по умолчанию `http://localhost:5000`). Без дополнительной настройки включается демонстрационный режим: тексты читаются из `DemoTexts`, в подвале страницы отображается «Демонстрационный режим · локальные тексты».

### Подключение FTP

Задайте базовый адрес каталога с текстами лицензий:

```powershell
$env:LICENSEGUIDE_FTP_BASE_URI = "ftp://user:password@example.org/licenses/"
dotnet run --project src/LicenseGuide.Web
```

Файлы должны называться `<id>.txt`, например `MIT.txt` и `Apache-2.0.txt`. Поддерживаются анонимный доступ и логин/пароль в URI. После запуска в подвале будет указан режим FTP.

## HTTP API

| Метод и маршрут | Назначение | Ответ |
|---|---|---|
| `GET /api/source` | Режим источника текстов | `200`, `{"mode":"demo"}` или `{"mode":"ftp"}` |
| `GET /api/licenses?commercial=&modify=&closedSource=` | Подбор лицензий | `200`, JSON-массив лицензий |
| `GET /api/licenses/{id}/text` | Текст лицензии | `200 text/plain`, `404` для неизвестного id, `503` при ошибке источника |

![Результаты подбора](evidence/ui/03-results-filtered.png)

## Тесты

### Модульные тесты

```powershell
dotnet test tests/LicenseGuide.UnitTests -c Release
```

17 тестов: фильтрация каталога, параметризованная матрица условий, успешная загрузка текста, неизвестный и пустой идентификатор, ошибка источника, отсутствие настроенного источника, передача `CancellationToken`. FTP заменён тестовым двойником `FakeLicenseTextSource`.

- [Лог выполнения](evidence/unit/02-after-implementation.log)
- [TRX-результат](evidence/unit/02-after-implementation.trx)
- [Скриншот отчёта](evidence/unit/02-test-results.png)

### Системные GUI-тесты

```powershell
dotnet test tests/LicenseGuide.UiTests -c Release
```

7 тестов Playwright: загрузка страницы, каталог без условий, фильтр по закрытому коду, все условия, открытие текста и возврат, ошибка 503 с кнопкой повтора, 404 для неизвестного id. Приложение запускается автоматически на свободном порту, браузер — Microsoft Edge в headless-режиме.

- [Лог выполнения](evidence/ui/07-test-run.log)
- [TRX-результат](evidence/ui/07-test-results.trx)
- [Скриншот отчёта](evidence/ui/07-test-results.png)

![Просмотр текста лицензии](evidence/ui/05-license-text.png)

## Проектирование и диаграммы

Модель хранится в `design/model/license-model.json`. Из неё генерируются C#-контракты, DDL-сценарий SQLite и PlantUML-диаграмма классов:

```powershell
python design/model/generate.py
python design/model/generate.py --check
```

Диаграммы вариантов использования, последовательностей, классов, компонентов и размещения лежат в `design/diagrams`. Рендеринг в PNG:

```powershell
python design/render_diagrams.py
```

![Диаграмма вариантов использования](design/diagrams/rendered/01-use-cases.png)

![Диаграмма классов](design/diagrams/rendered/04-classes.png)

## Сборка отчётов

```powershell
pip install python-docx
python reports/build_reports.py
```

Скрипт собирает три отчёта из фактических артефактов проекта: листингов кода, диаграмм, скриншотов и результатов тестов. Готовые файлы сохраняются в `reports/` в форматах DOCX и PDF.
