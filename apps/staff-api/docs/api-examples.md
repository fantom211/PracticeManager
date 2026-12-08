# Примеры вызовов Staff API

Все примеры рассчитаны на локальный запуск после миграций и сидера. Базовый адрес — `http://localhost:5081`, префикс API — `/api/v1`. Команды PowerShell требуют PowerShell 7, так как используют параметр `-Form` для multipart-загрузки.

## 1. Вход и служебные маршруты

```powershell
$base = "http://localhost:5081/api/v1"
$login = Invoke-RestMethod -Method Post "$base/auth/login" `
  -ContentType "application/json" `
  -Body (@{ email = "admin@example.com"; password = "Admin123!" } | ConvertTo-Json)
$h = @{ Authorization = "Bearer $($login.accessToken)" }
$env:STAFF_TOKEN = $login.accessToken
```

Демо-пользователи: `admin@example.com` / `Admin123!` (роль `admin`), `teacher@example.com` / `Teacher123!` и `smirnova@example.com` / `Teacher123!` (роль `teacher`). Ответ логина содержит `accessToken`, `tokenType`, `expiresAt` и `user` с полями `id`, `email`, `displayName`, `role`, `teacherId`. Эндпоинта `logout` нет: токен удаляется на клиенте.

```powershell
Invoke-RestMethod "$base/auth/me" -Headers $h
Invoke-RestMethod "http://localhost:5081/health"
Invoke-RestMethod "http://localhost:5081/ready"
```

`GET /health` возвращает текст `ok`, `GET /ready` — `{"status":"ready"}` или `503`. openAPI доступен по адресу `http://localhost:5081/openapi.json`.

```bash
curl -s http://localhost:5081/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"teacher@example.com","password":"Teacher123!"}'
```

## 2. Демо-идентификаторы

Идентификаторы детерминированы: `00000000-0000-0000-0000-{number:D12}`.

| Сущность | GUID |
|---|---|
| Специальность 09.02.07 | `00000000-0000-0000-0000-000000000001` |
| Группа ИС-21 | `00000000-0000-0000-0000-000000000011` |
| Преподаватель Иванов | `00000000-0000-0000-0000-000000000021` |
| Студент Иванов Максим | `00000000-0000-0000-0000-000000000071` |
| Практика активная | `00000000-0000-0000-0000-000000000081` |
| Участник практики 81 | `00000000-0000-0000-0000-0000081001` |
| Договор активный | `00000000-0000-0000-0000-000000000091` |
| Организация ООО «Альфа» | `00000000-0000-0000-0000-000000000061` |
| Учебный план | `00000000-0000-0000-0000-000000000201` |
| Строка плана ПМ.02 | `00000000-0000-0000-0000-0000020102` |

Примеры с `POST` создают новые записи и не нарушают демо-набор.

## 3. Списки и справочники

Разрешённые значения `{entity}`: `specialties`, `groups`, `students`, `teachers`, `professional-modules`, `practice-types`, `document-types`, `practice-catalog`.

```powershell
Invoke-RestMethod "$base/specialties?page=1&pageSize=20&sort=code:asc" -Headers $h
Invoke-RestMethod "$base/teachers/00000000-0000-0000-0000-000000000021" -Headers $h
```

Ответ списка: `{ "items": [...], "page": 1, "pageSize": 20, "total": 42 }`. `pageSize` ограничен диапазоном 1–100, сортировка задаётся как `sort=field:asc`. Неизвестные query-параметры игнорируются.

## 4. Организации и договоры

Обязателен только `name`. Некорректные ИНН, КПП или ОГРН дают `400` с словарём `errors`.

```powershell
$org = Invoke-RestMethod -Method Post "$base/organizations" -Headers $h `
  -ContentType "application/json" `
  -Body (@{ name = "ООО «Альфа»"; inn = "3906123456" } | ConvertTo-Json)
$orgId = $org.id
```

Создание договора: обязателен `organizationId`; по умолчанию статус `draft`, город `Янтарный`, срок на один год. `premises` необязателен.

```powershell
$contract = Invoke-RestMethod -Method Post "$base/contracts" -Headers $h `
  -ContentType "application/json" `
  -Body (@{
      organizationId = $orgId
      validFrom = "2027-01-01"
      validTo = "2027-12-31"
      premises = @(@{ name = "Основное помещение"; address = "ул. Советская, д. 1" })
    } | ConvertTo-Json -Depth 4)
$contractId = $contract.id
```

Предпросмотр значений, генерация DOCX и привязка практики:

```powershell
Invoke-RestMethod "$base/contracts/$contractId/preview-values" -Headers $h
Invoke-RestMethod -Method Post "$base/contracts/$contractId/generate" -Headers $h
Invoke-RestMethod -Method Post "$base/contracts/$contractId/practices" -Headers $h `
  -ContentType "application/json" `
  -Body (@{ practiceIds = @("00000000-0000-0000-0000-000000000081") } | ConvertTo-Json)
```

Активация требует сгенерированного файла и хотя бы одной практики. Загрузка подписанного скана использует multipart-поле `file`; допустимы `.pdf` и `.docx`, лимит 10 МБ.

```powershell
Invoke-RestMethod -Method Post "$base/contracts/$contractId/status" -Headers $h `
  -ContentType "application/json" -Body '{"status":"onApproval"}'
Invoke-RestMethod -Method Post "$base/contracts/$contractId/status" -Headers $h `
  -ContentType "application/json" -Body '{"status":"active"}'
Invoke-RestMethod -Method Post "$base/contracts/$contractId/files" -Headers $h `
  -Form @{ file = Get-Item ".\signed.pdf" }
Invoke-WebRequest "$base/contracts/$contractId/files/<fileId>/download" -Headers $h -OutFile signed-copy.pdf
```

Направление на практику; тело необязательно, ключ `date` — `yyyy-MM-dd`:

```powershell
Invoke-RestMethod -Method Post "$base/participants/00000000-0000-0000-0000-0000081001/direction" `
  -Headers $h -ContentType "application/json" -Body '{"date":"2027-03-01"}'
```

## 5. Практики и участники

Ключ `curriculumPracticeId` обязателен. Для ручного создания используйте `00000000-0000-0000-0000-000000000000`. Если указан GUID строки плана, группа должна совпадать со специальностью и годом набора.

```powershell
$practice = Invoke-RestMethod -Method Post "$base/practices" -Headers $h `
  -ContentType "application/json" `
  -Body (@{
      curriculumPracticeId = "00000000-0000-0000-0000-0000020102"
      groupId = "00000000-0000-0000-0000-000000000011"
      teacherId = "00000000-0000-0000-0000-000000000021"
      name = "Производственная практика ПМ.02"
      startDate = "2027-03-01"
      endDate = "2027-03-14"
    } | ConvertTo-Json)
$practiceId = $practice.id
```

Переход в `active` без преподавателя даёт `422` «Для начала практики назначьте преподавателя».

```powershell
Invoke-RestMethod -Method Post "$base/practices/$practiceId/status" -Headers $h `
  -ContentType "application/json" -Body '{"status":"planned"}'
Invoke-RestMethod -Method Post "$base/practices/$practiceId/status" -Headers $h `
  -ContentType "application/json" -Body '{"status":"active"}'
Invoke-RestMethod "$base/practices/$practiceId/readiness" -Headers $h
```

Студенты должны принадлежать группе практики; дубликат даёт `409`.

```powershell
$participants = Invoke-RestMethod -Method Post "$base/practices/$practiceId/participants" -Headers $h `
  -ContentType "application/json" `
  -Body (@{
      studentIds = @("00000000-0000-0000-0000-000000000071", "00000000-0000-0000-0000-000000000072")
      organizationId = "00000000-0000-0000-0000-000000000061"
    } | ConvertTo-Json -Depth 3)
$participantId = $participants.items[0].id
```

`progressPercent` вычисляется по этапам и не передаётся в теле:

```powershell
$stage = Invoke-RestMethod -Method Post "$base/practices/$practiceId/stages" -Headers $h `
  -ContentType "application/json" -Body (@{ name = "Подготовительный этап"; order = 1 } | ConvertTo-Json)
Invoke-RestMethod -Method Patch "$base/participants/$participantId/stages/$($stage.id)" -Headers $h `
  -ContentType "application/json" -Body '{"status":"completed"}'
Invoke-RestMethod "$base/participants/$participantId" -Headers $h
```

## 6. Задания и аттестация

Возврат задания требует комментария не короче 5 символов. В JSON используется `return`, а не C#-член `@return`.

```powershell
$task = Invoke-RestMethod -Method Post "$base/tasks" -Headers $h `
  -ContentType "application/json" `
  -Body (@{
      participantId = $participantId
      title = "Подготовить описание процесса"
      deadline = "2027-03-10"
    } | ConvertTo-Json)
Invoke-RestMethod -Method Post "$base/tasks/$($task.id)/review" -Headers $h `
  -ContentType "application/json" -Body '{"decision":"return","comment":"Добавьте сроки"}'
Invoke-RestMethod -Method Post "$base/tasks/$($task.id)/review" -Headers $h `
  -ContentType "application/json" -Body '{"decision":"accept"}'
```

Групповое задание и итоговая аттестация:

```powershell
Invoke-RestMethod -Method Post "$base/tasks/group" -Headers $h -ContentType "application/json" `
  -Body (@{ practiceId = $practiceId; title = "Общий отчёт по практике" } | ConvertTo-Json)
Invoke-RestMethod -Method Put "$base/participants/$participantId/assessment" -Headers $h `
  -ContentType "application/json" `
  -Body (@{
      grade = "4"
      result = "passed"
      comment = "Программа выполнена в полном объёме"
      assessedAt = "2027-03-14T10:00:00Z"
    } | ConvertTo-Json)
```

Оценки: `5`, `4`, `3`, `2`, `зачтено`, `не зачтено`. Результат — только `passed` или `failed`.

## 7. Проверка документов

Staff не генерирует отчёт, дневник, характеристику, индивидуальный план, приказ, график и аттестационный лист: сервис хранит и проверяет версии.

```powershell
$docs = Invoke-RestMethod "$base/participants/00000000-0000-0000-0000-0000081001/documents?status=submitted" -Headers $h
$documentId = $docs.items[0].id
Invoke-RestMethod "$base/documents/$documentId" -Headers $h
Invoke-RestMethod "$base/documents/$documentId/versions" -Headers $h
Invoke-WebRequest "$base/documents/$documentId/versions/<versionId>/download" -Headers $h -OutFile document.docx
```

Загрузка создаёт новую версию и переводит документ в `draft`, даже если прежняя версия была принята. Проверка записывает историю и сохраняет студенческое содержимое.

```powershell
Invoke-RestMethod -Method Post "$base/documents/$documentId/versions" -Headers $h `
  -Form @{ file = Get-Item ".\document.docx" }
Invoke-RestMethod -Method Post "$base/documents/$documentId/review" -Headers $h `
  -ContentType "application/json" -Body '{"decision":"return","comment":"Уточните даты"}'
Invoke-RestMethod "$base/documents/$documentId/reviews" -Headers $h
Invoke-RestMethod "$base/documents/completeness?practiceId=00000000-0000-0000-0000-000000000081" -Headers $h
Invoke-RestMethod "$base/documents/missing" -Headers $h
```

## 8. Импорт учебного плана

Предпросмотр создаёт или повторно использует черновик плана и сохраняет исходный файл в `storage/imports/{planId}`, но не заменяет строки плана. Подтверждение применяет строки в одной транзакции и активирует план.

```powershell
Invoke-WebRequest "$base/curriculum-plans/import-template" -Headers $h -OutFile curriculum-import.xlsx
Invoke-RestMethod -Method Post "$base/curriculum-plans/import/preview" -Headers $h -Form @{
  file = Get-Item ".\curriculum-import.xlsx"
  planId = "00000000-0000-0000-0000-000000000201"
  specialtyId = "00000000-0000-0000-0000-000000000001"
  admissionYear = "2024"
  academicYear = "2026/2027"
}
```

Ключи строки подтверждения: `rowNumber`, `professionalModule`, `practiceType`, `name`, `semester`, `course`, `hours`, `plannedStart`, `plannedEnd`, `errors`, `warnings`. Строки с непустыми `errors` отклоняются.

```powershell
$rows = @(@{
  rowNumber = 3
  professionalModule = "ПМ.02 Разработка и сопровождение информационных систем"
  practiceType = "Производственная практика"
  name = "Производственная практика ПМ.02"
  semester = 6
  course = 3
  hours = 144
  plannedStart = "2027-03-01"
  plannedEnd = "2027-03-14"
  errors = @()
  warnings = @()
})
Invoke-RestMethod -Method Post "$base/curriculum-plans/00000000-0000-0000-0000-000000000201/import/confirm" `
  -Headers $h -ContentType "application/json" -Body ($rows | ConvertTo-Json -Depth 4)
```

## 9. Панель, отчёты и аудит

```powershell
Invoke-RestMethod "$base/dashboard/summary" -Headers $h
Invoke-RestMethod "$base/dashboard/current-practices" -Headers $h
Invoke-RestMethod "$base/reports/summary?academicYear=2026/2027" -Headers $h
Invoke-WebRequest "$base/reports/practices/export?status=active" -Headers $h -OutFile practices.xlsx
Invoke-RestMethod "$base/audit-logs?page=1&pageSize=50&action=document.review" -Headers $h
```

Допустимые отчёты: `practices`, `students`, `documents`, `organizations`, `summary`. Журнал аудита доступен только `admin`.

## 10. Ошибки

Ошибки возвращаются как `application/problem+json` с полями `type`, `title`, `status`, `detail`, `instance`, `traceId` и необязательным `errors`. Заголовок `X-Trace-Id` совпадает с `traceId`.

```json
{
  "type": "urn:problem:status-422",
  "title": "Нарушение бизнес-правила",
  "status": 422,
  "detail": "Студенты не принадлежат группе практики",
  "instance": "/api/v1/practices/00000000-0000-0000-0000-000000000081/participants",
  "traceId": "0HN8TESTTRACEID",
  "errors": { "studentIds": ["00000000-0000-0000-0000-000000000076"] }
}
```

| Код | Типичная причина |
|---|---|
| `400` | отсутствует обязательный ключ, короткий комментарий при возврате |
| `401` | нет токена или токен истёк |
| `403` | `teacher` пытается выполнить административную операцию |
| `404` | ресурс отсутствует или скрыт от преподавателя |
| `409` | конфликт статусов, дубликат, параллельное изменение |
| `413` | файл больше лимита |
| `415` | неверное расширение или сигнатура файла |
| `422` | нарушение бизнес-правила |
| `429` | превышен лимит логина или загрузок |

Лимиты: логин — 10 попыток за 5 минут, загрузки — 30 запросов в минуту. При `429` клиент должен уважать `RetryAfter`.
