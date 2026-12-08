# Контракт фронтенда Staff API

Актуализация 07.12.2026: дополнительные контракты преподавателя, планирования,
шаблонов и студенческих событий описаны в [доработках интеграции](integration/implementation-2026-12.md).
Для своего teacher разрешены начало/завершение практики через существующий status API.
Каталог шаблонов хранит также студенческие коды, но не генерирует их в Staff.

Документ описывает фактический HTTP-контракт сервиса учебной части. Основа — контроллеры каталога `PracticeManager.Staff.Api/Controllers/`, сервисы приложения и `docs/decisions.md`. Фронтенд в репозитории не реализован, поэтому ниже перечислены только существующие маршруты и реальные ключи запросов; гипотетические эндпоинты не добавлены.

## 1. Общие соглашения

- Базовый адрес: `http://localhost:5081`. Префикс API: `/api/v1`.
- Все контроллеры требуют `Authorization: Bearer <token>` и роли `admin` или `teacher`. Исключение — `POST /api/v1/auth/login`.
- Эндпоинта `logout` нет: клиент удаляет токен локально.
- Ответы и запросы — JSON в `camelCase`. Перечисления сериализуются строками в camelCase. Даты — `yyyy-MM-dd`, моменты времени — ISO 8601 со смещением.
- Списки возвращают `{ "items": [...], "page": 1, "pageSize": 20, "total": 42 }`. `pageSize` ограничивается диапазоном 1–100.
- Поддержка сортировки: `sort=field:asc` или `sort=field:desc`; поле проверяется по свойствам первой записи, неизвестное поле игнорируется. `search` применяется как подстроковый поиск по текстовым полям.
- Неизвестные query-параметры попадают в словарь фильтров и игнорируются сервисами, если для них нет явной обработки.
- Каждый ответ содержит заголовок `X-Trace-Id`. Ошибки возвращаются как `application/problem+json`.
- Скорость запросов: логин — 10 попыток за 5 минут, загрузки — 30 запросов в минуту; при превышении `429` и `RetryAfter: 300`.

### 1.1. Формат ошибки

```json
{
  "type": "urn:problem:status-422",
  "title": "Нарушение бизнес-правила",
  "status": 422,
  "detail": "Студенты не принадлежат группе практики",
  "instance": "/api/v1/practices/00000000-0000-0000-0000-000000000081/participants",
  "traceId": "0HN8...",
  "errors": { "studentIds": ["00000000-0000-0000-0000-000000000099"] }
}
```

| Код | Когда возникает |
|---|---|
| `400` | некорректный JSON, отсутствует обязательное поле, слишком короткий комментарий при возврате |
| `401` | отсутствует, недействителен или истёк токен |
| `403` | Роль пользователя не позволяет операцию |
| `404` | ресурс не найден или скрыт от текущего teacher |
| `409` | конфликт статуса, дублирование или параллельное изменение (`xmin`) |
| `413` | файл больше лимита |
| `415` | расширение или сигнатура файла не поддерживаются |
| `422` | нарушение бизнес-правила |
| `429` | превышен лимит запросов |
| `503` | `/ready` при недоступной базе или хранилище |

## 2. Перечисления и подписи

| Перечисление | Допустимые значения |
|---|---|
| `DocumentStatus` | `notUploaded`, `draft`, `submitted`, `returned`, `accepted` |
| `ParticipantStatus` | `assigned`, `notStarted`, `inProgress`, `completed`, `failed` |
| `TaskStatus` | `assigned`, `inProgress`, `submitted`, `accepted`, `returned` |
| `StageStatus` | `notStarted`, `inProgress`, `completed` |
| `AssessmentResult` | `notAssessed`, `passed`, `failed` |
| `PracticeStatus` | `draft`, `planned`, `active`, `completed`, `cancelled` |
| `ContractStatus` | `draft`, `onApproval`, `active`, `expired`, `terminated` |
| `PlaceType` | `organization`, `college` |
| `ContractFileKind` | `generated`, `signedScan` |
| `PlanStatus` | `draft`, `active`, `archived` |
| `ReviewDecision` | `accept`, `return` (в C# — `ReviewDecision.@return`) |

Русские подписи берутся из `StatusLabels`: `notUploaded` — «Не загружен», `submitted` — «На проверке», `returned` — «Возвращён на доработку», `accepted` — «Принят», `inProgress` — «В процессе», `completed` — «Завершён», `failed` — «Не сдал», `notAssessed` — «Не аттестован», `passed` — «Аттестован», `onApproval` — «На согласовании», `active` для практики — «Идёт», для договора — «Действует», `expired` — «Истёк», `terminated` — «Расторгнут», `planned` — «Запланирована», `cancelled` — «Отменена».

Переходы статусов практики: `draft → planned|cancelled`, `planned → active|cancelled`, `active → completed|cancelled`, `completed` и `cancelled` терминальны. Для `active` обязателен `TeacherId`. Переходы договора: `draft → onApproval`, `onApproval → active|draft`, `active → expired|terminated`, `expired → terminated`, `terminated` терминален. Для `active` нужны сгенерированный файл и хотя бы одна связанная практика.

## 3. Ключи запросов и DTO

Ключи JSON совпадают с camelCase-именами свойств сущностей. Маппер `JsonMapper.Apply` сопоставляет их регистронезависимо, пропуская служебные поля `Id`, `CreatedAt`, `Status` и внешние ключи, явно запрещённые сервисом. `DateOnly` принимает только `yyyy-MM-dd`, `DateTimeOffset` — ISO 8601, перечисления — регистронезависимо.

| Операция | Обязательные ключи | Необязательные ключи |
|---|---|---|
| `POST /api/v1/auth/login` | `email`, `password` | — |
| `POST /api/v1/auth/change-password` | `currentPassword`, `newPassword` | — |
| `POST /api/v1/practices` | `curriculumPracticeId`, `groupId`, `name` | `teacherId`, `practiceTypeId`, `professionalModule`, `course`, `hours`, `startDate`, `endDate`, `academicYear` |
| `POST /api/v1/practices/{id}/status` | `status` | — |
| `POST /api/v1/practices/{id}/participants` | `studentIds` | `organizationId` |
| `POST /api/v1/practices/{id}/stages` | `name` | `order`, `description`, `plannedStart`, `plannedEnd` |
| `PATCH /api/v1/participants/{id}/stages/{stageId}` | `status` | — |
| `POST /api/v1/organizations` | `name` | `inn`, `kpp`, `ogrn`, реквизиты из раздела 6.3 промта |
| `POST /api/v1/contracts` | `organizationId` | `number`, `validFrom`, `validTo`, `programCode`, `programName`, `qualification`, `premises: [{ name, address }]` |
| `POST /api/v1/contracts/{id}/status` | `status` | — |
| `POST /api/v1/contracts/{id}/practices` | `practiceIds` | — |
| `POST /api/v1/participants/{id}/direction` | — | `date` |
| `POST /api/v1/tasks` | `participantId`, `title` | `description`, `deadline` |
| `POST /api/v1/tasks/group` | `practiceId`, `title` | `description`, `deadline` |
| `POST /api/v1/tasks/{id}/review` | `decision` | `comment` |
| `PUT /api/v1/participants/{id}/assessment` | `grade`, `result` | `comment`, `assessedAt` |
| `POST /api/v1/documents/{id}/review` | `decision` | `comment` |
| `POST /api/v1/curriculum-plans` | `academicYear`, `specialtyId`, `admissionYear` | `notes`, `status` |
| `POST /api/v1/curriculum-plans/{id}/practices` | `name` | `professionalModuleId`, `practiceTypeId`, `semester`, `course`, `hours`, `plannedStart`, `plannedEnd` |
| `POST /api/v1/curriculum-plans/{id}/import/confirm` | массив строк `CurriculumImportRow` | — |
| `PATCH /api/v1/settings/college` | camelCase-поля настроек | — |

`curriculumPracticeId` обязателен даже при ручном создании практики: используйте GUID строки учебного плана или `00000000-0000-0000-0000-000000000000`. Для `grade` допустимы `5`, `4`, `3`, `2`, `зачтено`, `не зачтено`; `result` — только `passed` или `failed`. Возврат задания или документа требует `comment` не короче 5 символов: «Возврат задания требует комментария не короче 5 символов» либо «Возврат документа требует комментария не короче 5 символов».

Загрузка файлов всегда использует multipart-поле `file`. Лимиты: договор и документ — `.pdf`/`.docx`, 10 МБ; шаблон — `.docx`, 5 МБ; импорт плана — `.xlsx`, 10 МБ. Сигнатура проверяется по первым байтам. Скачивание отдаёт корректный `Content-Type`, `Content-Length` и `Content-Disposition` с `filename*`.

## 4. Сценарии по макетам

### 4.1. Главная панель учебной части (рис. 2)

| Действие | Маршрут | Что использовать в карточках |
|---|---|---|
| KPI | `GET /api/v1/dashboard/summary` | текущие практики, всего студентов, завершили, на проверке, без документов |
| Текущие практики | `GET /api/v1/dashboard/current-practices` | группа, сроки, преподаватель, статус |
| Ближайшие сроки | `GET /api/v1/dashboard/upcoming-deadlines` | задания и даты окончания практик |
| Таблица практик | `GET /api/v1/practices?page=1&pageSize=20&status=active` | `statusLabel`, `participantCount`, `weekReadyPercent` |
| Кабинет преподавателя | `GET /api/v1/dashboard/teacher` | `summary`, `practices`, `pendingReviews` |

### 4.2. Учебные планы (рис. 3)

| Действие | Маршрут | Комментарий |
|---|---|---|
| Список | `GET /api/v1/curriculum-plans` | фильтры `academicYear`, `specialtyId`, `admissionYear`, `status` |
| Карточка | `GET /api/v1/curriculum-plans/{id:guid}` | шапка, строки, сводка импорта |
| Строки | `GET /api/v1/curriculum-plans/{id:guid}/practices` | постранично |
| Импорт | `GET /api/v1/curriculum-plans/import-template` | файл `curriculum-import.xlsx` |
| Предпросмотр | `POST /api/v1/curriculum-plans/import/preview` | multipart `file`, поля `planId`, `specialtyId`, `admissionYear`, `academicYear` |
| Подтверждение | `POST /api/v1/curriculum-plans/{id:guid}/import/confirm` | JSON-массив строк; план становится `active`, предыдущий активный с той же тройкой — `archived` |

Заголовки XLSX: `№`, `Профессиональный модуль`, `Вид практики`, `Наименование практики`, `Семестр`, `Курс`, `Часы`, `Дата начала`, `Дата окончания`. Строка предпросмотра содержит `rowNumber`, `professionalModule`, `practiceType`, `name`, `semester`, `course`, `hours`, `plannedStart`, `plannedEnd`, `errors`, `warnings`. Строки с `errors` не применяются: сервис отвечает `422` с «Исправьте ошибки в строках импорта».

### 4.3. Карточка практики (рис. 4)

| Действие | Маршрут | Комментарий |
|---|---|---|
| Просмотр | `GET /api/v1/practices/{id:guid}` | `practice`, `stages`, `participantCount`, `contracts`, `readiness` |
| Изменение | `PATCH /api/v1/practices/{id:guid}` | только поля шапки, `curriculumPracticeId` не меняется |
| Статус | `POST /api/v1/practices/{id:guid}/status` | тело `{"status":"planned"}` |
| Участники | `GET /api/v1/practices/{id:guid}/participants` | ФИО, группа, организация, руководитель, статус |
| Добавление | `POST /api/v1/practices/{id:guid}/participants` | `studentIds` из группы практики |
| Этапы | `GET|POST /api/v1/practices/{id:guid}/stages` | `PATCH|DELETE /stages/{stageId:guid}` |
| Готовность | `GET /api/v1/practices/{id:guid}/readiness` | недостающие организации, договоры, руководители, документы |
| Договоры | `GET|POST /api/v1/practices/{id:guid}/contracts` | привязка через `contractId` |

### 4.4. Кабинет преподавателя (рис. 5)

Teacher использует `GET /api/v1/dashboard/teacher`, `GET /api/v1/practices` и `GET /api/v1/practices/{id:guid}/participants`. Список ограничен практиками, где `TeacherId` или резервный руководитель совпадает с пользователем. Чужая практика возвращает `404`. Преподаватель с ролью `teacher` может создавать задания, проверять задания, отмечать этапы и проверять документы в пределах своей практики; административные операции (создание практики, изменение участников, статусы практики, настройки, шаблоны, аудит) доступны только `admin`.

### 4.5. Проверка документа (рис. 6)

| Действие | Маршрут | Комментарий |
|---|---|---|
| Список документов участника | `GET /api/v1/participants/{id:guid}/documents` | фильтры `documentTypeId`, `status` |
| Карточка | `GET /api/v1/documents/{id:guid}` | статус, доступные действия, текущая версия |
| История версий | `GET /api/v1/documents/{id:guid}/versions` | версии неизменяемы |
| Скачивание | `GET /api/v1/documents/{id:guid}/versions/{versionId:guid}/download` | файл из хранилища |
| Проверка | `POST /api/v1/documents/{id:guid}/review` | `decision`, `comment` |
| История проверок | `GET /api/v1/documents/{id:guid}/reviews` | решения `accept` или `return` |
| Исправленная версия | `POST /api/v1/documents/{id:guid}/versions` | multipart `file`; документ переходит в `draft` |
| Комплектность | `GET /api/v1/documents/completeness?practiceId=...` | счётчики и процент |
| Не загруженные | `GET /api/v1/documents/missing` | участники с `notUploaded > 0` |

### 4.6. Отчёты и аналитика (рис. 9)

`GET /api/v1/reports/{report}` возвращает `{ "report": "...", "items": [...] }`, `GET /api/v1/reports/{report}/export` — XLSX. Допустимые значения `report`: `practices`, `students`, `documents`, `organizations`, `summary`. Фильтры: `academicYear`, `groupId`, `practiceTypeId`, `status`, `teacherId`, `specialtyId`. KPI дублируются через `GET /api/v1/dashboard/summary`.

## 5. Полный перечень реализованных маршрутов

| Группа | Маршруты |
|---|---|
| Аутентификация | `POST /api/v1/auth/login`, `GET /api/v1/auth/me`, `POST /api/v1/auth/change-password` |
| Справочники | `GET|POST /api/v1/{entity}`, `GET|PATCH|DELETE /api/v1/{entity}/{id:guid}` |
| Настройки | `GET|PATCH /api/v1/settings/college` |
| Организации | `GET|POST /api/v1/organizations`, `GET|PATCH|DELETE /api/v1/organizations/{id:guid}`, `GET /api/v1/organizations/without-active-contract` |
| Договоры | `GET|POST /api/v1/contracts`, `GET|PATCH|DELETE /api/v1/contracts/{id:guid}`, `POST /api/v1/contracts/{id:guid}/status`, `POST /api/v1/contracts/{id:guid}/generate`, `GET|POST /api/v1/contracts/{id:guid}/files`, `GET /api/v1/contracts/{id:guid}/files/{fileId:guid}/download`, `DELETE /api/v1/contracts/{id:guid}/files/{fileId:guid}`, `GET /api/v1/contracts/{id:guid}/preview-values`, `POST /api/v1/contracts/{id:guid}/practices`, `DELETE /api/v1/contracts/{id:guid}/practices/{practiceId:guid}`, `POST /api/v1/participants/{id:guid}/direction` |
| Практики | `GET|POST /api/v1/practices`, `GET|PATCH|DELETE /api/v1/practices/{id:guid}`, `POST /api/v1/practices/{id:guid}/status`, `GET|POST /api/v1/practices/{id:guid}/participants`, `DELETE /api/v1/practices/{id:guid}/participants/{participantId:guid}`, `GET|PATCH /api/v1/participants/{id:guid}`, `GET /api/v1/participants/{id:guid}/tasks`, `GET /api/v1/participants/{id:guid}/diary`, `GET|POST /api/v1/practices/{id:guid}/stages`, `PATCH|DELETE /api/v1/practices/{id:guid}/stages/{stageId:guid}`, `PATCH /api/v1/participants/{id:guid}/stages/{stageId:guid}`, `GET /api/v1/practices/{id:guid}/readiness`, `GET|POST /api/v1/practices/{id:guid}/contracts`, `DELETE /api/v1/practices/{id:guid}/contracts/{contractId:guid}` |
| Задания | `GET|POST /api/v1/tasks`, `POST /api/v1/tasks/group`, `GET|PATCH|DELETE /api/v1/tasks/{id:guid}`, `POST /api/v1/tasks/{id:guid}/review` |
| Аттестация | `GET /api/v1/assessments`, `GET|PUT|DELETE /api/v1/participants/{id:guid}/assessment` |
| Документы | `GET /api/v1/documents`, `GET /api/v1/participants/{id:guid}/documents`, `GET /api/v1/documents/{id:guid}`, `GET /api/v1/documents/{id:guid}/versions`, `GET /api/v1/documents/{id:guid}/versions/{versionId:guid}/download`, `POST /api/v1/documents/{id:guid}/versions`, `POST /api/v1/documents/{id:guid}/review`, `GET /api/v1/documents/{id:guid}/reviews`, `GET /api/v1/documents/completeness`, `GET /api/v1/documents/missing` |
| Шаблоны | `GET|POST /api/v1/document-templates`, `GET|PATCH|DELETE /api/v1/document-templates/{id:guid}`, `POST /api/v1/document-templates/{id:guid}/activate`, `GET /api/v1/document-templates/{id:guid}/download`, `POST /api/v1/document-templates/{id:guid}/validate` |
| Учебные планы | `GET|POST /api/v1/curriculum-plans`, `GET|PATCH|DELETE /api/v1/curriculum-plans/{id:guid}`, `GET|POST /api/v1/curriculum-plans/{id:guid}/practices`, `PATCH|DELETE /api/v1/curriculum-plans/{id:guid}/practices/{rowId:guid}`, `GET /api/v1/curriculum-plans/import-template`, `POST /api/v1/curriculum-plans/import/preview`, `POST /api/v1/curriculum-plans/{id:guid}/import/confirm` |
| Dashboard | `GET /api/v1/dashboard/summary`, `/current-practices`, `/teacher`, `/upcoming-deadlines` |
| Отчёты | `GET /api/v1/reports/{report}`, `GET /api/v1/reports/{report}/export` |
| Аудит | `GET /api/v1/audit-logs` |
| Инфраструктура | `GET /health`, `GET /ready`, `GET /openapi.json`, `/swagger` |

Разрешённые значения `{entity}` для Generic CRUD: `specialties`, `groups`, `students`, `teachers`, `professional-modules`, `practice-types`, `document-types`, `practice-catalog`. Любое другое значение даёт `404` с сообщением «Неизвестный справочник».

## 6. Особые правила интерфейса

1. Кнопки административных изменений скрываются для `teacher`; при прямом вызове сервис всё равно возвращает `403` или `404`.
2. После успешного `POST`, создающего ресурс, используйте объект из тела ответа; заголовок `Location` не формируется.
3. `DELETE` возвращает `204` без тела.
4. Удаление невозможно, если есть связанные записи: например, договор с файлами или практикой, участник с документами или аттестацией, активный шаблон, черновик практики с участниками.
5. Изменение статусов выполняется отдельными POST-запросами; `PATCH` не меняет `status`.
6. `progressPercent` пересчитывается сервисом по этапам и не должен редактироваться напрямую.
7. `GET /api/v1/audit-logs` доступен только `admin`; иначе «Журнал аудита доступен только учебной части».
8. При `429` нужно уважать `RetryAfter` и не повторять логин сразу.
9. Загрузка исправленной версии документа всегда создаёт новую запись и переводит статус в `draft`, даже если предыдущая версия была `accepted`.
