# Student API: сущности и контракт для преподавателя и учебной части

Актуализация подключения: существующий Staff backend из
`C:/dev/opencode/teacher/PracticeManager` поддерживается режимом `Staff`.
Он содержит роли преподавателя и учебной части. Доступные реальные маршруты,
настройки и отсутствующие контракты перечислены в разделах «Нужные API» файлов
`apiforprepod.md` и `apiforuchebka.md`. Режим `Http` ниже относится к будущим
готовым snapshot endpoints, а не к обязательной доработке существующего Staff.
Количество практик и этапов не фиксировано: источник — учебный план.

Документ описывает backend студенческого кабинета и способы взаимодействия
с ним из сервисов преподавателя и учебной части. Составлено по текущему коду.

Связанные документы:
- [apiforprepod.md](apiforprepod.md) — API преподавателя и его frontend.
- [apiforuchebka.md](apiforuchebka.md) — API учебной части и её frontend.

Обозначения: **реализовано** — есть в Student API; **тестовое** — работает только
при явном включении заглушок; **предлагается** — контракт для будущей реализации.

## 1. Адреса и границы доступа

Student API: `http://127.0.0.1:5080`, базовый префикс `/api`.
В Docker внутренний адрес — `http://backend:8080`.
Студенческий frontend работает на `http://127.0.0.1:3000`.
`GET /health` расположен вне `/api`. Swagger `/swagger` и его JSON
`/swagger/v1/swagger.json` включаются только в Development.

**Важно:** текущие обычные `/api/*` используют `CurrentStudentProvider` и работают
от имени одного демостудента. Полноценной авторизации пользователя/сервиса нет.
Передача произвольного `studentId` в query не переключает контекст.
Это не готовый публичный межсервисный API для всех студентов колледжа.

Преподавательский frontend должен обращаться к своему backend, frontend учебной
части — к своему. Доступ к Student API и передача данных выполняются сервером,
а не прямым редактированием его PostgreSQL или файлового каталога.

## 2. Кто владеет данными

| Данные | Владелец | Как используются другими сервисами |
|---|---|---|
| Профиль студента, группа, специальность | Учебная часть | Student API получает через Academic API и хранит проекцию |
| Учебный план, ПМ, УП/ПП, сроки и плановые часы этапов | Учебная часть | Student API получает план через Academic API |
| Фактический статус, текущий этап, выполненные часы, оценка | Преподаватель | Student API получает через Teacher API |
| Текст и требования выданного задания | Преподаватель | Student API хранит локальный снимок для отображения и DOCX |
| Загруженные файлы и их версии, содержимое документа | Студент | Преподаватель получает события и ссылки для скачивания |
| Выполненные работы, навыки и дидактические единицы отчёта | Студент | Преподаватель получает изменения и факт отправки отчёта |
| Содержимое дневника | Студент | Преподаватель получает событие с записями |
| Проверки документов, комментарии, статус печати и сроки сдачи | Преподаватель | Student API получает их в teaching snapshot |
| Уведомления студента и отметка прочтения | Student API | Не путать с уведомлениями преподавателя |
| Очередь исходящих событий | Student API | Внутренний механизм, не справочник для frontend |

Локальная таблица в Student API не означает, что студент является владельцем всех
её полей. При синхронизации преподавательский снимок не должен затирать файл,
текст отчёта или даты его отправки, а учебный план — факт прохождения и оценки.

## 3. Идентификаторы и форматы

- Имена JSON-полей — `camelCase`, ID — UUID.
- Даты — `YYYY-MM-DD`; моменты времени — ISO 8601 с часовым смещением.
- `practiceId` — экземпляр практики группы.
- `participantId` — участие конкретного студента в практике. Именно он используется
  в `/api/internships/{participantId}` и `/api/practices/{participantId}`.
- `stageId` — `PracticeStage.Id`; `ParticipantStage.Id` — другой идентификатор.
- `documentId` — карточка документа; `DocumentVersion.Id` — UUID версии;
  `versionNumber` — целое число `1,2,3...` в пределах документа.
- `statusLabel`, коды ПМ/УП/ПП и ФИО — отображаемые значения, не внешние ключи.
- Между отдельными БД нужны одинаковые UUID либо согласованная таблица соответствий.
  Сопоставлять записи только по имени или названию группы нельзя.
- `filePath` — внутренний относительный путь. Он не позволяет другому сервису
  прочитать файл и не должен заменять download API.

## 4. Сущности студенческого backend

Точные модели находятся в `Domain/Entities/Entities.cs` и
`Domain/Entities/StudentOutboxMessage.cs`. Ниже перечислены хранимые поля;
навигационные свойства не являются JSON-контрактом.

### Основные студенческие данные

| Сущность | Поля | Для кого важна |
|---|---|---|
| `Student` | `id,lastName,firstName,middleName,fullNameDative,fullNameGenitive,groupId,studentNumber,phone,email` | Учебная часть ведёт профиль, преподаватель связывает работы со студентом |
| `PracticeParticipant` | `id,practiceId,studentId,organizationId,externalSupervisorName,externalSupervisorPosition,externalSupervisorPhone,status,result,progressPercent,currentStageId` | Обоим сервисам для назначения и сопоставления ID |
| `ParticipantStage` | `id,participantId,stageId,status,completedHours,completedAt` | Преподаватель ведёт фактический прогресс |
| `Document` | `id,participantId,practiceStageId,templateId,documentTypeId,name,status,printStatus,isRequired,dueDate,content,currentVersionId,createdAt,updatedAt,deletedAt` | Преподаватель проверяет документ; учебная часть определяет требования |
| `DocumentVersion` | `id,documentId,versionNumber,fileName,filePath,contentType,sizeBytes,sha256,source,teacherComment,createdAt` | Преподавателю нужны конкретная версия, файл и контрольная сумма |
| `TeacherComment` | `id,documentId,versionNumber,authorName,authorRole,kind,summary,fullText,createdAt` | Преподаватель создаёт, Student API отображает |
| `DiaryEntry` | `id,participantId,date,workDescription,supervisorMark,sortOrder` | Преподавателю для просмотра дневника |
| `ParticipantAssignment` | `id,participantId,templateId,title,instructorContent,requirements,templateVersion,assignedAt,completedTasks,acquiredSkills,didacticUnits,reportUpdatedAt,reportSubmittedAt` | Снимок задания преподавателя и отчёт студента |
| `Task` | `id,participantId,title,description,deadline,status,teacherComment,isGroup,createdAt` | Отдельные оперативные задачи преподавателя |
| `Assessment` | `id,participantId,teacherId,grade,result,comment,assessedAt` | Итог преподавателя, отображаемый студенту |
| `Notification` | `id,studentId,title,message,isRead,link,createdAt` | События кабинета студента |

`Task` не равен `ParticipantAssignment`. Отчёт по заданию на практику относится
к `ParticipantAssignment`, а не к произвольной оперативной задаче.
Изменение `AssignmentTemplate` не должно менять уже выданный снимок задания.

### Справочники и плановые данные

| Сущность | Поля |
|---|---|
| `Specialty` | `id,code,name` |
| `StudentGroup` | `id,name,specialtyId,admissionYear,graduationYear` |
| `Teacher` | `id,lastName,firstName,middleName,position,phone,email` |
| `Organization` | `id,name,inn,ogrn,legalAddress,actualAddress,phone,email,contactPerson` |
| `PracticeType` | `id,name,description` |
| `Curriculum` | `id,specialtyId,name,admissionYear,graduationYear` |
| `ProfessionalModule` | `id,curriculumId,code,name,order` |
| `CurriculumPractice` | `id,professionalModuleId,practiceTypeId,name,course,semester,totalHours,order` |
| `Practice` | `id,groupId,teacherId,practiceTypeId,professionalModuleId,curriculumPracticeId,name,professionalModule,course,hours,startDate,endDate,status,createdAt` |
| `PracticeStage` | `id,practiceId,order,name,description,course,semester,plannedStart,plannedEnd,plannedHours` |
| `DocumentType` | `id,code,name,description,generationEnabled` |
| `PracticeTypeDocumentType` | `id,practiceTypeId,documentTypeId,isRequired,order,stageOrder` |
| `DocumentTemplate` | `id,code,documentTypeId,practiceTypeId,professionalModule,name,fileName,filePath,placeholdersJson,version,isActive,sha256,createdAt` |
| `AssignmentTemplate` | `id,practiceTypeId,curriculumPracticeId,title,instructorContent,requirements,version,isActive,createdAt` |

Плановая иерархия: `Curriculum -> ProfessionalModule -> CurriculumPractice`.
Реализация для группы: `Practice -> PracticeStage`; участие:
`PracticeParticipant -> ParticipantStage/Document/DiaryEntry/ParticipantAssignment/Assessment`.
Состав практик в ПМ и состав этапов каждой практики задаёт учебная часть.
Количество не фиксировано: в интерфейсе и API используются списки из учебного плана.
Плановые часы не заменяют выполненные. Календарная дата не включает практику:
текущая определяется явным `Practice.Status == inProgress`.

### Очередь исходящих событий

`StudentOutboxMessage` хранится в `student_outbox_messages`:
`id,payload,createdAt,deliveredAt,nextAttemptAt,attempts,lastError`.
`payload` — JSON события `StudentChangeEvent`, а не файл документа.
Публичного API просмотра/редактирования очереди сейчас нет.

## 5. Действующие методы чтения Student API

Все методы таблицы **реализованы**, но ограничены контекстом демостудента.
Преподаватель может использовать их на тестовом стенде для чтения работ и файлов;
для production нужен отдельный защищённый сервисный доступ.

| Метод | Ответ / использование |
|---|---|
| `GET /health` | Проверка работоспособности процесса, не проверка доступности всех внешних API |
| `GET /api/me` | `MeResponse`: профиль, группа, специальность, курс и контакты |
| `GET /api/internships` | `InternshipsResponse {modules,ungrouped}`; ПМ и участия в практиках |
| `GET /api/internships/{participantId}` | `InternshipDetailResponse`: этапы, организация, руководители, документы, задание, оценка |
| `GET /api/dashboard` | `DashboardResponse`: текущие/предстоящие, история, сроки, проблемы и сводка |
| `GET /api/assignments` | `AssignmentsResponse {items}` — список выданных заданий |
| `GET /api/outstanding` | `OutstandingResponse {items}` — невыполненные требования |
| `GET /api/progress` | `ProgressResponse {overall,internships}` — фактическая сводка |
| `GET /api/practices` | `PracticesResponse {current,history}` — старый совместимый формат |
| `GET /api/practices/current` | `PracticeCurrentResponse`; `404`, если текущей нет |
| `GET /api/practices/{participantId}` | `PracticeCurrentResponse` для указанного участия |
| `GET /api/practices/{participantId}/tasks` | `TaskItem[]` |
| `GET /api/practices/{participantId}/diary` | `DiaryEntryDto[]` |
| `GET /api/tasks` | `TaskItem[]` всех участий текущего студента |
| `GET /api/documents?participantId={uuid}&status={status}` | `DocumentListItem[]`; оба фильтра необязательны |
| `GET /api/documents/{id}` | `DocumentDetailResponse`: содержимое, версии, комментарии, доступные действия |
| `GET /api/documents/{id}/comments` | `TeacherCommentDto[]` |
| `GET /api/documents/{id}/download?version={number}` | Файл конкретной версии; без `version` — текущая |
| `GET /api/documents/{id}/preview?version={number}` | Файл для просмотра; без `version` — текущая |
| `GET /api/document-templates?participantId={uuid}` | `DocumentTemplateDto[]`; контекст необязателен |
| `GET /api/staff/shared-templates` (unified frontend/mock) | ?????? ?????????????? ???????? ??????; ???????? `/templates` ?????????? ?? ?????? ? ????????? Student API. ? ???????? backend ????? ?????????????? ?????? ? ???????? ?? ??????????? ????????. |
| `GET /api/document-templates/{id}/download` | DOCX-файл шаблона |
| `GET /api/notifications` | `NotificationDto[]` студента, не преподавателя |

Учебной части обычно нужны идентификаторы назначений и сводки, а не содержимое
каждого студенческого файла. Преподавателю — карточка участия, документ нужной
версии, дневник и отчёт. Разрешения и область данных должны проверяться backend,
а не только фильтрами frontend.

## 6. Студенческие команды: не использовать как служебное редактирование

Следующие методы **реализованы для действий студента**. Преподаватель и учебная
часть не должны вызывать их от имени студента для выдачи плана или проверки работы.

| Метод | Тело | Результат |
|---|---|---|
| `POST /api/documents/{id}/generate` | `{templateId:null или UUID}` | `{document:DocumentDetailResponse,warnings:string[]}` |
| `POST /api/documents/{id}/versions` | `multipart/form-data`, поле `file` | `DocumentDetailResponse` |
| `PUT /api/documents/{id}/content` | `{content:string}` | `DocumentDetailResponse` |
| `POST /api/documents/{id}/submit` | Без тела | `DocumentDetailResponse` |
| `DELETE /api/documents/{id}` | Без тела | `204`, мягкое удаление |
| `PUT /api/practices/{participantId}/diary` | `{entries:[{date,workDescription,supervisorMark}]}` | `DiaryEntryDto[]`; заменяет набор записей |
| `PUT /api/internships/{participantId}/assignment/report` | `{completedTasks,acquiredSkills,didacticUnits}` | `AssignmentDto` |
| `POST /api/internships/{participantId}/assignment/report/submit` | Без тела | `AssignmentDto` |
| `POST /api/notifications/{id}/read` | Без тела | `NotificationDto` |
| `POST /api/notifications/read-all` | Без тела | `{updated:number}` |

`supervisorMark` пока присутствует в студенческом DTO дневника: это ограничение
прототипа, не готовая модель разграничения прав преподавателя и студента.

Документы DOCX/PDF проверяются по содержимому, максимальная загрузка — 10 МБ.
Версии файлов не перезаписываются: создаётся следующий `versionNumber`.
Студент может удалить только `submitted` или `returned` документ; принятое
содержимое недоступно для студенческого редактирования. Отправленный отчёт
по заданию блокируется для изменения. Повторная отправка/пустой отчёт даёт `409`.

## 7. Основные DTO для потребителей

### Профиль и дневник

```text
MeResponse:
  id,fullName,shortName,group,specialtyCode,specialtyName,course,studentNumber,phone,email

DiaryEntryDto:
  id,date,workDescription,supervisorMark

TaskItem:
  id,title,description,deadline,status,statusLabel,teacherComment,isGroup
```

### Документ и версии

```text
DocumentListItem:
  id,name,typeCode,typeName,status,statusLabel,updatedAt,teacherComment,
  currentVersionNumber,canGenerate,canUpload,canSubmit,canDelete,
  printStatus,printStatusLabel,isRequired,dueDate,stageId,stageName

DocumentDetailResponse:
  id,name,typeCode,typeName,status,statusLabel,content,updatedAt,teacherComment,
  versions:DocumentVersionDto[],canGenerate,canUpload,canSubmit,
  previewUrl,downloadUrl,canDelete,comments:TeacherCommentDto[],
  printStatus,printStatusLabel,isRequired,dueDate,stageId,stageName

DocumentVersionDto:
  id,versionNumber,source,sourceLabel,fileName,sizeBytes,createdAt,teacherComment,downloadUrl

TeacherCommentDto:
  id,documentId,versionNumber,authorName,authorRole,kind,summary,fullText,createdAt

DocumentTemplateDto:
  id,code,name,documentTypeCode,professionalModule,version,fileName,sizeBytes,downloadUrl
```

`DocumentDetailResponse.id` — ID документа, а `versions[].id` — UUID версии.
Для действующего download API нужен **номер** версии в query, не UUID версии.
`versionNumber` комментария может быть `null`: это комментарий к документу в целом.
`kind` комментария — строка, например `return`, `acceptance`, `clarification`.
Флаги `can*` — разрешения для студента, не разрешения преподавателя на проверку.

### Задание, оценка и участие

```text
AssignmentDto:
  id,title,instructorContent,requirements,templateVersion,assignedAt,
  completedTasks,acquiredSkills,didacticUnits,reportUpdatedAt,reportSubmittedAt,canEditReport

AssessmentInfo:
  grade,result,resultLabel,date,comment

InternshipDetailResponse:
  participantId,practiceName,practiceType,practiceCode,practiceKind,practiceIndex,
  moduleId,moduleCode,moduleName,specialtyCode,specialtyName,dateStart,dateEnd,
  organization,collegeSupervisor,organizationSupervisor,status,statusLabel,progressPercent,
  stagesTotal,stagesCompleted,stagesInProgress,stagesProblem,plannedHours,completedHours,
  documentsTotal,documentsAccepted,documentsOutstanding,currentStage,stages,otherDocuments,
  assignment,assessment

InternshipStageDto:
  id,order,course,semester,name,description,plannedStart,plannedEnd,plannedHours,
  completedHours,status,statusLabel,isOverdue,hasProblems,documents:StageDocumentDto[]

StageDocumentDto:
  id,name,typeCode,typeName,electronicStatus,electronicStatusLabel,printStatus,
  printStatusLabel,isRequired,dueDate,updatedAt,teacherComment,canGenerate,canUpload,canSubmit
```

Точные типы, nullable-поля и состав остальных сводных DTO определены в
`Contracts/ProfileContracts.cs`, `PracticeContracts.cs`, `DocumentContracts.cs`,
`WorkspaceContracts.cs`, `NotificationContracts.cs`.

## 8. Как преподаватель получает студенческие изменения

**Реализовано:** Student API отправляет события **в Teacher API**:

```text
POST {TeacherApi.BaseUrl}/api/v1/student-events
Content-Type: application/json
Idempotency-Key: {eventId}
Authorization: Bearer {service-token}  # если настроен
```

Это endpoint получателя, который должен реализовать преподавательский backend.
Он **не расположен на Student API**. Учебная часть не получает эти события:
студенческие файлы и проверки не относятся к её плановым данным.

```json
{
  "eventId": "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
  "studentId": "00000000-0000-0000-0000-000000000001",
  "kind": "StudentDocumentSubmitted",
  "resource": "/api/documents/bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb/submit",
  "occurredAt": "2026-12-07T15:00:00Z",
  "payload": {
    "id": "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
    "name": "Отчёт по практике",
    "status": "submitted"
  }
}
```

`payload` в примере сокращён. В действительности используется полный JSON
успешного ответа исходного студенческого endpoint:

| `kind` | Действие студента | Форма `payload` |
|---|---|---|
| `StudentDocumentVersionUploaded` | Генерация | `{document:DocumentDetailResponse,warnings:string[]}` |
| `StudentDocumentVersionUploaded` | Загрузка версии | `DocumentDetailResponse` |
| `StudentDocumentContentUpdated` | Сохранение текста документа | `DocumentDetailResponse` |
| `StudentDocumentSubmitted` | Отправка документа | `DocumentDetailResponse` |
| `StudentDocumentDeleted` | Мягкое удаление | `{}`; ID извлекается из `resource` |
| `StudentDiaryUpdated` | Сохранение дневника | `DiaryEntryDto[]`; актуальный набор записей |
| `StudentAssignmentReportUpdated` | Сохранение отчёта по заданию | `AssignmentDto` |
| `StudentAssignmentReportSubmitted` | Отправка отчёта по заданию | `AssignmentDto` |

`resource` — относительный путь, не полный URL. У события документа нет отдельного
верхнеуровневого `participantId`: получателю нужна связь document -> participant
в своей проекции. В событиях дневника/отчёта participantId содержится в пути.
Для `StudentDocumentVersionUploaded` получатель должен поддержать обе формы payload.

### Обязательства получателя

1. Проверить сервисную авторизацию, владельца ресурса и соответствие `studentId`.
2. Сохранить событие или его обработку надёжно; ответить успешным HTTP-статусом
   только после принятия ответственности за дальнейшую обработку.
3. Дедуплицировать по `eventId`. Повтор события должен быть безопасен и получать
   успешное подтверждение, а не создавать вторую работу/версию.
4. Не считать `occurredAt` идентификатором версии или гарантированной ревизией агрегата.
5. При необходимости скачать **конкретную** версию файла по `downloadUrl`, а не
   брать текущую версию, которая могла уже измениться.

Изменение студента и outbox сохраняются в одной транзакции. Студент получает
`X-Teacher-Delivery: queued`: сохранено локально и поставлено в очередь,
но не обязательно уже доставлено преподавателю. Неуспешная студенческая операция
не создаёт события. Отправщик работает каждые 5 секунд, повторяет ошибки с
задержкой до 300 секунд; раннее недоставленное событие блокирует следующие.
После перезапуска очередь остаётся в PostgreSQL. Доставка at-least-once;
для нескольких экземпляров backend дополнительно нужен lease/lock отправщика.

## 9. Как внешние сервисы передают данные студенту

**Реализовано:** Student API сам запрашивает снимки у внешних сервисов:

| Получатель запроса | Метод, который он должен реализовать | Ответ |
|---|---|---|
| Academic API | `GET /api/v1/students/{studentId}/academic-snapshot` | `AcademicStudentSnapshot` |
| Teacher API | `GET /api/v1/students/{studentId}/teaching-snapshot` | `TeacherStudentSnapshot` |

Точные DTO — `Contracts/ExternalApiContracts.cs` и `IntegrationStubContracts.cs`.
Состав снимков подробно описан в разделах 8 `apiforprepod.md` и 5 `apiforuchebka.md`.

Academic snapshot содержит профиль и план назначенных практик. Teaching snapshot —
факт прохождения, руководителей, место практики, задания, задачи, проверки и оценку.
Сервис-получатель GET должен построить ответ из **своих данных**, а не синхронно
вызывать `/api/internships` или `/api/documents` Student API: студенческий запрос
сам вызывает эти snapshot API, поэтому обратный вызов создаст рекурсию.

Перед обычным бизнес-запросом студент обновляет локальную проекцию из обоих
снимков. Ошибка/таймаут внешнего чтения даёт `502`; скрытого fallback нет.
Локальные уведомления, health, Swagger и тестовые integration-stubs исключены
из автоматического обновления проекции.

### Режимы и конфигурация

По умолчанию оба клиента используют `Stub`: HTTP-сообщения обрабатываются
`ExternalApiStubHandler` внутри процесса с JSON из демобазы. Отдельного сетевого
вызова нет. Тестовые события подтверждаются `202` и отмечаются как `STUB` в логе;
это не подтверждение сохранения в настоящем преподавательском сервисе.

Настройки окружения Student API для сети:

```text
ExternalApis__Academic__Mode=Http
ExternalApis__Academic__BaseUrl=http://academic-api:8080/
ExternalApis__Academic__BearerToken=<service-token>
ExternalApis__Teacher__Mode=Http
ExternalApis__Teacher__BaseUrl=http://teacher-api:8080/
ExternalApis__Teacher__BearerToken=<service-token>
```

Для Docker Compose используются `.env`-переменные `ACADEMIC_API_MODE`,
`ACADEMIC_API_URL`, `ACADEMIC_API_TOKEN`, `TEACHER_API_MODE`, `TEACHER_API_URL`,
`TEACHER_API_TOKEN`. Режимы независимы, таймаут каждого HTTP-вызова — 10 секунд.
Внешний Staff API должен реализовать новые snapshot/event-пути либо adapter:
наличие его обычных преподавательских CRUD ещё не обеспечивает интеграцию.

## 10. Тестовые методы Student API

Следующие методы **реализованы, но выключены по умолчанию**.
Включение в процессе студента: `IntegrationStubs__Enabled=true`.
Они не защищены авторизацией; использовать только на изолированном стенде.

| Метод | Назначение |
|---|---|
| `GET /api/integration-stubs/catalog` | Существующие practiceId, participantId, stageId и связи |
| `GET /api/integration-stubs/academic-snapshot` | Получить ответ AcademicApiClient для демостудента |
| `GET /api/integration-stubs/teaching-snapshot` | Получить ответ TeacherApiClient для демостудента |
| `PUT /api/integration-stubs/academic/practices/{practiceId}/plan` | Обновить существующий план практики |
| `PUT /api/integration-stubs/teacher/participants/{participantId}/progress` | Задать статус, текущий этап и выполненные часы |
| `POST /api/integration-stubs/teacher/documents/{documentId}/review` | Принять/вернуть текущую отправленную версию |

Тела команд:

```text
AcademicPlanInput:
  startDate,endDate,hours,
  stages:[{id,order,name,course,semester,plannedStart,plannedEnd,plannedHours}]

TeacherProgressInput:
  status,currentStageId,stages:[{stageId,status,completedHours}]

TeacherReviewInput:
  versionNumber,decision,authorName,comment
```

Для plan нужны уникальные ID этапов, уникальный положительный порядок, корректные даты и сумма часов;
уменьшение часов ниже уже выполненных даёт `409`. Для review `decision` — `accept`
или `return`, при возврате нужен комментарий, документ должен быть `submitted`
и номер версии должен совпадать с текущим. Повтор уже выполненной проверки — `409`.
Успех записывающих методов — `204`; неверное тело — `400`; неизвестный объект — `404`.

Тестовые входящие команды нужны для проверки и изменения DB-backed mock.
Они не заменяют исходящие вызовы Student API и не являются готовым защищённым
административным API преподавателя или учебной части.

## 11. Статусы и ошибки

| Область | Значения |
|---|---|
| Электронный документ | `notUploaded,draft,submitted,returned,accepted` |
| Печать | `notSubmitted,submitted,accepted,returned` |
| Участие / практика | `assigned,notStarted,inProgress,completed,failed` |
| Этап | `notStarted,inProgress,completed` |
| Задача | `assigned,inProgress,submitted,accepted,returned` |
| Результат оценки | `notAssessed,passed,failed` |
| Источник версии | `generated,uploaded,seed` |

`notRequired` не является значением `PrintStatus` студента. Электронный статус
и статус печати независимы. Проверка отправленного документа проходит через
`DocumentStatusPolicy`; приём документа не должен самостоятельно завершать практику.

| HTTP | Смысл |
|---|---|
| `400` | Некорректные поля/тело запроса |
| `404` | Объект отсутствует, не виден текущему студенту или test API выключен |
| `409` | Запрещённый переход, устаревшая версия, повторная отправка |
| `413` | Файл превышает лимит |
| `415` | Неподдерживаемое содержимое файла |
| `502` | Ошибка чтения внешнего Academic/Teacher API или несогласованный снимок |

Ошибки могут возвращаться как ProblemDetails либо старый объект с `detail`.
Нельзя считать, что все старые маршруты возвращают полностью одинаковую оболочку.

## 12. Ограничения и необходимые production API

В текущем варианте:
- Нет сервисной авторизации и выбора произвольного студента на входе Student API.
- Снимки требуют существующих согласованных UUID участников, групп и этапов.
  Массовое создание новых назначений и справочников ими не реализовано.
- Версии файлов передаются ссылками, не байтами в событии. Нет отдельного
  межсервисного механизма доступа к файлу вместо демостуденческого контекста.
- Метаданные и файлы новых DOCX-шаблонов не импортируются снимком автоматически.
- Нет revision/ETag снимков и защиты прогресса от запоздавшего внешнего ответа.
- Нет полной проверки «одна текущая практика на студента» между всеми практиками.
- `ProblemStageDto.stageId` сейчас используется как ID документа для перехода
  на его карточку; это не надёжный источник `PracticeStage.Id`.
- Списки документов в этапах workspace пока не отфильтрованы по этапу;
  `otherDocuments` используется UI как общий список документов практики.

Для production **предлагаются, пока отсутствуют** отдельные защищённые методы:

| Метод | Потребитель / назначение |
|---|---|
| `GET /api/integrations/students/{studentId}/participants` | Преподаватель/учебная часть: сопоставление назначений и ID |
| `GET /api/integrations/students/{studentId}/participants/{participantId}/work` | Преподаватель: документы, дневник и отчёт с проверкой области доступа |
| `GET /api/integrations/documents/{documentId}/versions/{versionNumber}/download` | Преподаватель: конкретный файл с сервисной авторизацией |
| `GET /api/integrations/students/{studentId}/progress` | Преподаватель/учебная часть: согласованная сводка |

Не выдавать эти предлагаемые пути за уже доступные endpoints. Обязательны
проверки прав на конкретную группу/студента, аудит и сопоставление UUID.
Учебная часть не должна менять файлы/отчёты студента, преподаватель — плановые
данные через студенческие команды, а frontend — имитировать успешную запись
локальным изменением объекта.

## 13. Исходники контракта

- `backend/PracticeManager.Api/Features/*` — действующие маршруты.
- `backend/PracticeManager.Api/Contracts/*` — точные формы JSON.
- `backend/PracticeManager.Api/Domain/Entities/*` — хранимые сущности.
- `backend/PracticeManager.Api/Domain/Enums/Enums.cs` — статусы.
- `backend/PracticeManager.Api/Services/ExternalApis/*` — исходящие клиенты, заглушки, синхронизация и очередь.
- `backend/PracticeManager.Api/Middleware/ExternalApisMiddleware.cs` — постановка событий и обновление проекции.
- `backend/PracticeManager.Api/Services/DocumentStatusPolicy.cs` — переходы документов.
- `scripts/test-integration-stubs.ps1` — HTTP-проверка тестовых входящих методов.
- `scripts/mock-external-apis.mjs` — временный HTTP peer для проверки исходящих вызовов.
