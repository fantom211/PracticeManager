# Шаблоны документов и таблиц

Этот документ описывает, как устроены DOCX-шаблоны договора и направления, как работает рендер, как проверяются плейсхолдеры и как создаётся XLSX-шаблон импорта учебного плана. Источник фактов — `DocxRenderer`, `DocxEditor`, `TokenDictionary`, `TemplateManifest`, инструмент `PracticeManager.Staff.Tools` и манифесты в каталоге `templates/`.

## 1. Граница генерации

Staff-сервис генерирует DOCX только для двух документов:

| Код | Назначение | Маршрут генерации |
|---|---|---|
| `contract` | договор о практической подготовке с приложениями 1–2 | `POST /api/v1/contracts/{id:guid}/generate` |
| `direction` | направление на практику | `POST /api/v1/participants/{id:guid}/direction` |

Характеристика, отчёт по практике, дневник, индивидуальный план, приказ, график и аттестационный лист не генерируются. Сервис только хранит загруженные версии, проверяет их, принимает или возвращает. Студенческий сервис остаётся владельцем их содержимого.

## 2. Состав файлов

| Путь | Роль |
|---|---|
| `templates/contract.docx` | согласованный шаблон договора, три секции, включая ландшафтное приложение 1 |
| `templates/direction.docx` | согласованный шаблон направления, одна секция |
| `templates/contract.json` | манифест договора: код, токены, блоки, число секций, SHA-256 |
| `templates/direction.json` | манифест направления |
| `PracticeManager.Staff.Tools/Program.cs` | создание и проверка шаблонов, создание XLSX-шаблона |
| `docs/source/*.docx` | локальные исходники заказчика; игнорируются Git |
| `storage/contracts/{id}/v{n}.docx` | неизменяемые сгенерированные версии договора |
| `storage/imports/{planId}` | исходный XLSX, сохранённый при предпросмотре |

Команды инструмента:

```powershell
dotnet run --project PracticeManager.Staff.Tools -- normalize-templates
dotnet run --project PracticeManager.Staff.Tools -- verify
dotnet run --project PracticeManager.Staff.Tools -- curriculum-template
```

`normalize-templates` создаёт оба DOCX и оба манифеста заново. `verify` проверяет оба шаблона и возвращает код `2` при любом замечании. `curriculum-template` создаёт `curriculum-import.xlsx` с листом «Практики» и примером строки.

## 3. Синтаксис токенов

Токен записывается как `{{token}}`; допустимые имена описываются регулярным выражением `[a-z0-9_]+`. Регистр имеет значение: `{{contract_number}}` и `{{Contract_Number}}` — разные строки, но словарь разрешает только нижний регистр. Токен может быть разбит между несколькими OpenXML-элементами `w:t`, поэтому замена выполняется по суммарному тексту абзаца, а не по одному `Run`.

Рендер редактирует DOCX на месте: открывает файл через `WordprocessingDocument.Open(stream, true)`, меняет текст в `word/document.xml`, колонтитулах и таблицах, затем сохраняет поток. Стили, тема, `settings.xml`, `numbering.xml` и связи не пересобираются. Word и LibreOffice не вызываются, HTML и PDF в DOCX не конвертируются.

### 3.1. Разрешённые токены

| Группа | Токены |
|---|---|
| Колледж | `college_full_name`, `college_short_name`, `college_legal_address`, `college_actual_address`, `college_phone`, `college_email`, `college_director_position`, `college_director_position_genitive`, `college_director_full_name`, `college_director_name_genitive`, `college_director_short_name`, `college_director_authority`, `college_director_acting_form` |
| Договор | `contract_number`, `contract_date`, `contract_date_long`, `contract_city`, `contract_valid_from`, `contract_valid_to` |
| Организация | `organization_full_name`, `organization_name_quoted`, `organization_legal_form_genitive`, `organization_inn`, `organization_kpp`, `organization_ogrn`, `organization_okpo`, `organization_okved`, `organization_legal_address`, `organization_postal_address`, `organization_phone`, `organization_email`, `organization_contact_person`, `organization_contact_person_position`, `organization_contact_person_phone`, `organization_director_position`, `organization_director_position_genitive`, `organization_director_full_name`, `organization_director_name_genitive`, `organization_director_short_name`, `organization_director_authority`, `organization_director_acting_form` |
| Образовательная программа | `program_level`, `program_kind`, `program_code`, `program_name`, `qualification`, `year` |
| Направление | `direction_number`, `direction_date`, `student_dative_full_name`, `student_genitive_full_name`, `student_group`, `specialty_code`, `specialty_name`, `student_course`, `education_form`, `practice_name`, `practice_type`, `professional_module`, `practice_hours`, `date_start`, `date_end`, `organization_supervisor_full_name`, `organization_supervisor_position`, `college_supervisor_full_name`, `college_supervisor_position`, `college_supervisor_short_name`, `city` |
| Блоки | `component_name`, `component_program`, `component_practice_type`, `component_course_form`, `component_students_count`, `component_period`, `premises_name`, `premises_address` |

Полный авторитетный список — `TokenDictionary.All`. Неизвестный токен приводит к `422` с текстом «Неизвестные токены в шаблоне».

## 4. Блочные плейсхолдеры

Договор содержит два повторяющихся блока:

| Имя блока | Открывающий маркер | Закрывающий маркер | Обязательные токены строки |
|---|---|---|---|
| `component_rows` | `{{#component_rows}}` | `{{/component_rows}}` | `component_name`, `component_program`, `component_practice_type`, `component_course_form`, `component_students_count`, `component_period` |
| `premises_rows` | `{{#premises_rows}}` | `{{/premises_rows}}` | `premises_name`, `premises_address` |

Блок разворачивается по массиву строк: для каждого элемента создаётся копия строки таблицы, затем маркеры удаляются. Пустой массив — ошибка `422` «Для блока ... не передано ни одной строки». Непарные маркеры обнаруживаются валидацией шаблона. После замены не должно остаться ни одного `{{`.

## 5. Формат манифеста

Манифест — JSON с PascalCase-свойствами класса `TemplateManifest`:

```json
{
  "Code": "direction",
  "DocumentType": "direction",
  "Version": 1,
  "Tokens": ["college_full_name", "direction_number"],
  "Blocks": [],
  "Sections": 1,
  "Sha256": "ff9527cc53f3c49743fe7b30606d86b56dd446fa7d1e29bfce64344c20389d8c"
}
```

Поля:

- `Code` — код генерации, `contract` или `direction`;
- `DocumentType` — тип документа из домена, в текущих файлах совпадает с `Code`;
- `Version` — версия манифеста, сейчас `1` у обоих шаблонов;
- `Tokens` — список обязательных значений, которые рендер требует от сервиса;
- `Blocks` — список блочных плейсхолдеров;
- `Sections` — ожидаемое число секций: `3` для договора, `1` для направления;
- `Sha256` — контрольная сумма DOCX на момент создания манифеста.

Фактические значения: `templates/contract.json` содержит `Code = "contract"`, `DocumentType = "contract"`, `Version = 1`, `Sections = 3`, `Sha256 = "de0f1afbe105d9058e5c46ae3df08e683430046bfa373cc979e0bfa2e230d6f0"`; `templates/direction.json` — `ff9527cc53f3c49743fe7b30606d86b56dd446fa7d1e29bfce64344c20389d8c`.

## 6. Конвейер генерации

1. Проверить существование файла `{code}.docx`; при отсутствии — `422` «Шаблон ... не найден».
2. Загрузить `{code}.json` через `TemplateManifest.Load`.
3. Проверить, что для каждого токена манифеста есть значение; пропущенные перечисляются в ошибке `422`.
4. Проверить, что каждый блок непуст и что в его строках есть обязательные токены.
5. Скопировать DOCX в `MemoryStream` и открыть для редактирования.
6. Заменить простые токены в основном документе и колонтитулах, собирая текст по `w:t`.
7. Развернуть `component_rows` и `premises_rows`.
8. Убедиться, что не осталось `{{`, число секций совпадает с манифестом, а договор сохранил ландшафтную секцию приложения 1.
9. Сохранить DOCX, вернуть имя `{code}-yyyyMMdd-HHmmss.docx`, content type `application/vnd.openxmlformats-officedocument.wordprocessingml.document` и словарь подставленных значений.

`ContractService` записывает результат в `contracts/{contractId}/v{version}.docx` и добавляет `ContractFile` с `kind = generated`. Сгенерированная версия не перезаписывает предыдущую. Для направления создаётся отдельный файл, а номер берётся из `counters` с областью `direction`.

## 7. Проверка шаблонов

`DocxRenderer.ValidateTemplate` проверяет:

- наличие файла и `word/document.xml`;
- отсутствие комментариев DOCX;
- известность каждого найденного токена по `TokenDictionary.All`;
- парность `{{#component_rows}}`/`{{/component_rows}}` и `{{#premises_rows}}`/`{{/premises_rows}}`;
- число секций — 3 для договора и 1 для направления;
- наличие ландшафтной секции в договоре.

Через API доступны `GET /api/v1/document-templates/{id:guid}` с полями `template`, `placeholders`, `validation` и `POST /api/v1/document-templates/{id:guid}/validate`, который возвращает `templateId`, `code`, `valid`, `issues`, `placeholders`. Загрузка шаблона с замечаниями отклоняется с `422`; активация также повторно запускает валидацию.

## 8. Версионирование и активация

Шаблон загружается через `POST /api/v1/document-templates` с multipart-полями `file` и `metadata`. Ключи `metadata`: `code` (`contract` или `direction`), необязательные `name`, `practiceTypeId`, `documentTypeId`, `professionalModule`. Разрешён только DOCX до 5 МБ с корректной ZIP-сигнатурой и записью `[Content_Types].xml`.

Сервис вычисляет `version` как максимум среди шаблонов с тем же `code`, `practiceTypeId` и `professionalModule`, плюс один. Новый шаблон сохраняется с `isActive = false`. `POST /api/v1/document-templates/{id:guid}/activate` деактивирует предыдущий активный шаблон той же области и включает выбранный. Удаление активного шаблона или шаблона, используемого документами, запрещено.

Пример загрузки:

```bash
curl -X POST "http://localhost:5081/api/v1/document-templates" \
  -H "Authorization: Bearer $STAFF_TOKEN" \
  -F "file=@contract.docx" \
  -F 'metadata={"code":"contract","name":"Договор о практической подготовке"}'
```

## 9. XLSX-шаблон учебного плана

`ExcelService.CreateCurriculumTemplate` создаёт лист «Практики». Заголовки во второй строке:

| A | B | C | D | E | F | G | H | I |
|---|---|---|---|---|---|---|---|---|
| `№` | `Профессиональный модуль` | `Вид практики` | `Наименование практики` | `Семестр` | `Курс` | `Часы` | `Дата начала` | `Дата окончания` |

Третья строка содержит пример: `ПМ.02 Разработка и сопровождение информационных систем`, `Производственная практика`, 6 семестр, 3 курс, 144 часа, даты `2027-03-01` и `2027-03-14`.

Импорт двухфазный. `POST /api/v1/curriculum-plans/import/preview` принимает `file` и необязательные поля `planId`, `specialtyId`, `admissionYear`, `academicYear`; сохраняет исходный файл в `storage/imports/{planId}` и возвращает `CurriculumImportPreview`. `POST /api/v1/curriculum-plans/{id:guid}/import/confirm` принимает исправленный массив строк, заменяет строки плана в одной транзакции, архивирует предыдущий активный план с той же тройкой `specialtyId`/`admissionYear`/`academicYear` и активирует текущий.

## 10. Как добавить шаблон

1. Подготовить нейтральный DOCX без реальных персональных данных; исходники из `docs/source/` в репозиторий не коммитятся.
2. Вставить разрешённые токены и маркеры блоков; сохранить число секций.
3. Обновить `TokenDictionary.All` и манифест только если появился новый токен.
4. Выполнить `normalize-templates` и `verify`; устранить все замечания.
5. Загрузить файл через API, проверить `validation`, затем активировать нужную область.
6. Проверить генерацию на демо-договоре или демо-участнике: DOCX должен открываться, содержать все приложения и не иметь `{{`.

Новый код шаблона, отличный от `contract` и `direction`, требует изменения `AllowedCodes`, манифеста и рендера: текущий API не принимает другие коды. Это осознанная граница скоупа.
