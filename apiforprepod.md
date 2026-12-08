# API преподавателя и интеграция со студенческим кабинетом

## Нужные API

### Результат сверки существующего backend

Проверены исходники `C:/dev/opencode/teacher/PracticeManager/src` и живой сервис
на порту `5081`. Это общий Staff API с ролями `teacher` и `admin` (учебная часть),
а не только преподавательский сервер. В студенческий backend добавлен режим
`Staff`: `StaffSnapshotAdapter` собирает внутренние снимки через **существующие**
маршруты ниже. На сервере Staff создавать придуманные snapshot endpoints для
этого режима не нужно. Старый `Http` оставлен для будущего готового snapshot API.

| Реальный метод Staff API | Использование адаптером |
|---|---|
| `POST /api/v1/auth/login` | Получение и обновление Bearer-токена по настроенным Email/Password |
| `GET /api/v1/participants/{id}` | Связь со студентом/практикой, организация, статусы этапов, текущий этап, оценка |
| `GET /api/v1/practices/{id}` | Обёртка `{practice,stages,...}`, плановые реквизиты и список этапов |
| `GET /api/v1/teachers/{id}` | Части ФИО, должность и телефон руководителя |
| `GET /api/v1/organizations/{id}` | Обёртка `{organization,...}` с реквизитами и контактами |
| `GET /api/v1/participants/{id}/tasks` | Настоящие задачи, сроки, статусы и комментарии |
| `GET /api/v1/participants/{id}/documents` | Постраничный список документов участника |
| `GET /api/v1/documents/{id}` | `{document,versions,reviews,...}`; решения проверок существующих версий |

Оценка уже входит в карточку участника: дополнительный GET assessment не требуется.
Отзывы читаются из `reviews`, а не заменяются выдуманными комментариями.
Перед применением проверки сравниваются SHA256 файлов: разные файлы `v1` в двух
БД не считаются одной версией. Для исторических проверок нужен отдельный импорт
версий; пока применяются проверки сопоставленного текущего файла.

### Чего действительно нет: контракты для реализации

Все пути ниже — **нужные, но пока отсутствующие** в проверенном Staff backend.
Это не описание уже доступных методов.

| Нужный API / поле | Предлагаемый контракт | Текущая заглушка |
|---|---|---|
| Приём изменений студента | `POST /api/v1/student-events`, `StudentChangeEvent`, `Idempotency-Key` | `StaffApiAdapterHandler` возвращает `501`; событие остаётся в PostgreSQL outbox и повторяется |
| Фактические часы этапов | Добавить `completedHours` в `GET /participants/{id}` для каждого `stages[]`; запись через преподавательский API прогресса | Явный массив `completedHours` в настройках сопоставления, без вывода часов из процентов/статуса |
| Задание на практику | `GET /api/v1/participants/{id}/assignment`: `AssignmentDto` | Локальный демоснимок преподавательского задания; `Task` его не заменяет |
| Изменения/отправка отчёта по заданию | Обработка `StudentAssignmentReportUpdated/Submitted` в API событий | `501`, нет ложного подтверждения внешнего сохранения |
| Срок сдачи документа | Поле `dueDate` в карточке документа и `PATCH /api/v1/documents/{id}/deadline` | Локальный демосрок |
| Печатный статус | Поле `printStatus` в карточке и `PATCH /api/v1/documents/{id}/print-status` | Локальный демостатус печати |
| Комментарий без решения accept/return | `POST /api/v1/documents/{id}/comments` с `kind,summary,fullText,versionNumber` | Отдельная заглушка Teacher UI; реальные решения читаются через существующий `reviews` |
| Уведомления преподавателя | `GET /api/v1/notifications`, `POST /notifications/{id}/read`, `POST /notifications/read-all` | Явная HTTP-заглушка Teacher UI; не относится к уведомлениям студента |

Существующий `POST /documents/{id}/versions` нельзя использовать как замену всему
API событий: он создаёт версию с новым номером и сбрасывает документ в `draft`,
не выполняет submit/delete/diary/report и не гарантирует идемпотентность.
Student API его для доставки событий не вызывает. Отсутствующая операция не
возвращает выдуманный `ok:true`.

### Подключение и сопоставление UUID

Настройки процесса Student API:

```text
ExternalApis__Academic__Mode=Staff
ExternalApis__Teacher__Mode=Staff
ExternalApis__Staff__BaseUrl=http://teacher-api:8080/
ExternalApis__Staff__Email=<service-account-email>
ExternalApis__Staff__Password=<secret>
ExternalApis__Staff__BindingsJson=<JSON mappings>
```

Вместо Email/Password можно задать `ExternalApis__Staff__BearerToken`.
Для Docker Compose: `ACADEMIC_API_MODE=Staff`, `TEACHER_API_MODE=Staff`,
`STAFF_API_URL`, `STAFF_API_EMAIL`, `STAFF_API_PASSWORD`, `STAFF_API_TOKEN`,
`STAFF_API_BINDINGS_JSON`. Пароли и токены не коммитить.
Назначенная сервисная учётная запись должна иметь необходимые права чтения:
teacher видит только свои практики, для профиля/плана нескольких преподавателей
может потребоваться admin. Backend не обходит проверку прав.

Формат `BindingsJson` (четыре этапа здесь только пример, количество не фиксировано):

```json
{
  "localStudentId":"11111111-1111-4111-8111-111111111111",
  "studentId":"22222222-2222-4222-8222-222222222222",
  "allowUnmappedFixtures":false,
  "participants":{
    "33333333-3333-4333-8333-333333333333":{
      "participantId":"44444444-4444-4444-8444-444444444444",
      "plannedHours":[36,36,36,36],
      "completedHours":[36,36,18,0]
    }
  },
  "documents":{
    "55555555-5555-4555-8555-555555555555":"66666666-6666-4666-8666-666666666666"
  }
}
```

Ключи participants/documents — локальные UUID, значения — Staff UUID. Если ID
участия не задан и `allowUnmappedFixtures=false`, используется тот же UUID,
а ошибка реального GET возвращается наружу, не подменяется fixture.
`allowUnmappedFixtures=true` — только явный деморежим для несопоставленных участий:
они остаются локальными фикстурами, что логируется. Это отсутствие данных/сопоставления,
**не отсутствие API**. Сопоставление по ФИО не выполняется.
Число значений часов должно совпасть с числом этапов, а сумма plannedHours — с
Hours практики из Staff. Если заглушка не согласована, возвращается ошибка,
а не автоматически придуманное распределение часов.

В текущем Staff `PracticeStatus` отличается: `draft/planned -> notStarted`,
`active -> inProgress`, `completed -> completed`, `cancelled -> failed`.
Его смена статуса практики сейчас разрешена только admin. Правило «статус задаёт
преподаватель» потребует изменения **прав существующего** `POST /practices/{id}/status`,
а не ещё одного дублирующего endpoint.

Практики и этапы не имеют фиксированной численности: их задаёт учебный план.
В текущем Staff демо четыре этапа — адаптер получает все четыре. Добавленные
этапы создаются в локальной проекции, удалённые из плана архивируются, чтобы
не терять привязку старых документов. Демо с шестью практиками и тремя этапами
в исходном сидере — пример данных, не ограничение системы.

Таймаут отдельного Staff HTTP-запроса — 10 секунд, сборки снимка — 60 секунд.
Постраничные списки читаются полностью. Реальные `401/403/404/500` не заменяются
заглушкой. Код внешнего репозитория при подключении не изменяется.

Документ составлен по исходникам этого репозитория. Это контракт интеграции, а не
утверждение, что все перечисленные методы уже реализованы внешним Staff API.
Парный документ: [apiforuchebka.md](apiforuchebka.md).

## 1. Что существует сейчас

| Компонент | Адрес по умолчанию | Состояние |
|---|---|---|
| Student API | `http://127.0.0.1:5080` | Реализован в `backend/PracticeManager.Api` |
| Student UI | `http://127.0.0.1:3000` | Использует `/api/*`, проксируемые к Student API |
| Teacher UI | `http://127.0.0.1:3001` | Исходники в `teacher-frontend`, вызывает `/api/v1/*` |
| Staff API | `http://127.0.0.1:5081` | Исходники `C:/dev/opencode/teacher/PracticeManager` проверены; содержит преподавателя и учебную часть (admin) |
| Academic API | Не задан | Предлагаемый отдельный сервис учебной части |

Student API **вызывает API учебной части и преподавателя через typed HttpClient**.
Перед студенческими бизнес-запросами он получает два снимка и обновляет локальную
проекцию данных. После изменения дневника, отчёта или документа создаётся событие
в PostgreSQL outbox и отправляется Teacher API. По умолчанию транспорт — `Stub`:
заглушка отвечает на HTTP-сообщения без отдельного сервера, используя демоданные
из локальной БД. Переключение на настоящую сеть — `Mode=Http`, описание в разделе 8.
Базы `db` и `teacher-db` отдельные: внешний Staff API должен реализовать новые
snapshot/event-контракты; одних его старых CRUD недостаточно для обмена.

В Student API нет авторизации: `CurrentStudentProvider` выбирает демостудента.
Его `/api/me` нельзя использовать как авторизацию преподавателя. Teacher UI
передаёт запросы через серверный proxy с cookie `teacher_token` в Bearer-заголовок.
Для промышленной интеграции нужны отдельные сервисные права и проверка владельца.

## 2. Формат и идентификаторы

- JSON-поля: `camelCase`; ID: UUID; даты: `YYYY-MM-DD`; моменты времени: ISO 8601.
- `practiceId` — практика группы; `participantId` — участие конкретного студента.
  Они **не взаимозаменяемы**. Студенческие URL `/practices/{id}` используют именно `participantId`.
- `stageId` — `PracticeStage.Id`, не ID `ParticipantStage`.
- `documentId` — документ; `DocumentVersion.Id` и целочисленный `versionNumber` — разные значения.
- Строки `statusLabel`, названия и коды для экрана не должны служить внешними ключами.
- Для отдельных БД требуется таблица соответствий ID или единые UUID при импорте.
  Совпадение ФИО/кода ПМ не является надёжным сопоставлением.

## 3. Сущности студента, которые нужны преподавателю

| Сущность | Основные поля | Назначение / владелец |
|---|---|---|
| `Teacher` | `id,lastName,firstName,middleName,position,phone,email` | Справочник преподавателей, учебная часть |
| `Practice` | `id,groupId,teacherId,practiceTypeId,professionalModuleId,curriculumPracticeId,name,hours,startDate,endDate,status` | План учебной части; `status` меняет преподаватель |
| `PracticeParticipant` | `id,practiceId,studentId,organizationId,currentStageId,status,result,progressPercent,externalSupervisorName/Position/Phone` | Участие студента, место практики, текущий этап |
| `PracticeStage` | `id,practiceId,order,name,course,semester,plannedStart,plannedEnd,plannedHours` | Этап из плана учебной части |
| `ParticipantStage` | `id,participantId,stageId,status,completedHours,completedAt` | Фактическое прохождение, преподаватель |
| `Task` | `id,participantId,title,description,deadline,status,teacherComment,isGroup,createdAt` | Операционное задание студенту |
| `AssignmentTemplate` | `id,practiceTypeId,curriculumPracticeId,title,instructorContent,requirements,version,isActive,createdAt` | Шаблон задания преподавателя |
| `ParticipantAssignment` | `id,participantId,templateId,title,instructorContent,requirements,templateVersion,assignedAt,completedTasks,acquiredSkills,didacticUnits,reportUpdatedAt,reportSubmittedAt` | Снимок выданного задания и отчёт студента |
| `Document` | `id,participantId,practiceStageId,templateId,documentTypeId,name,status,printStatus,isRequired,dueDate,content,currentVersionId,createdAt,updatedAt,deletedAt` | Карточка отчётного документа |
| `DocumentVersion` | `id,documentId,versionNumber,fileName,contentType,sizeBytes,sha256,source,teacherComment,createdAt` | Неизменяемая версия файла |
| `TeacherComment` | `id,documentId,versionNumber,authorName,authorRole,kind,summary,fullText,createdAt` | Комментарий к документу/версии |
| `DiaryEntry` | `id,participantId,date,workDescription,supervisorMark,sortOrder` | Дневник; основное содержимое вводит студент |
| `Assessment` | `id,participantId,teacherId,grade,result,comment,assessedAt` | Итоговая оценка преподавателя |
| `Notification` | `id,studentId,title,message,isRead,link,createdAt` | Уведомление студента, не преподавателя |

`Task` и `ParticipantAssignment` не одна сущность. Нынешний Teacher UI показывает
операционные `Task` в разделе заданий; будущий редактор задания на практику
должен работать с `AssignmentTemplate`/`ParticipantAssignment`, а не подменять их задачами.
Поля `filePath` внутренние: между сервисами передавать защищённый URL или байты,
а не локальный путь чужого контейнера.

## 4. Полный реестр действующих Student API

Этот реестр также относится к интеграции учебной части. Все методы ниже уже
объявлены в `Features/*`, но читают/меняют только демостудента, не произвольный ID студента.
Типы ответов точно определены в `backend/PracticeManager.Api/Contracts/*`.

| Метод и путь | Вход / ответ |
|---|---|
| `GET /health` | Проверка работоспособности; путь без `/api` |
| `GET /api/me` | Профиль студента (`MeResponse`) |
| `GET /api/dashboard` | `DashboardResponse`: `active,history,upcomingDeadlines,notifications,problemStages,outstandingCount,unreadNotifications,overall` |
| `GET /api/internships` | `InternshipsResponse`: `modules[],ungrouped[]`; каждый модуль содержит `internships[]` |
| `GET /api/internships/{participantId}` | `InternshipDetailResponse`: план, организация, руководители, этапы, документы, задание, оценка |
| `GET /api/assignments` | `AssignmentsResponse {items:[AssignmentListItem]}` |
| `PUT /api/internships/{participantId}/assignment/report` | `{completedTasks,acquiredSkills,didacticUnits}`; ответ `AssignmentDto` |
| `POST /api/internships/{participantId}/assignment/report/submit` | Без тела; ответ `AssignmentDto`; повторная отправка/пустой отчёт: `409` |
| `GET /api/outstanding` | `OutstandingResponse {items:[OutstandingItemDto]}` |
| `GET /api/progress` | `ProgressResponse {overall,internships}` |
| `GET /api/practices` | `PracticesResponse {current,history}` — совместимый старый формат |
| `GET /api/practices/current` | `PracticeCurrentResponse` либо `404`, если текущей нет |
| `GET /api/practices/{participantId}` | `PracticeCurrentResponse` |
| `GET /api/practices/{participantId}/tasks` | `TaskItem[]` |
| `GET /api/practices/{participantId}/diary` | `DiaryEntryDto[]` |
| `PUT /api/practices/{participantId}/diary` | `{entries:[{date,workDescription,supervisorMark}]}`; заменяет записи дневника, ответ массив |
| `GET /api/tasks` | `TaskItem[]` |
| `GET /api/documents?participantId={uuid}&status={status}` | Необязательные фильтры; ответ `DocumentListItem[]` |
| `GET /api/documents/{id}` | `DocumentDetailResponse`, включая версии, комментарии и разрешённые действия |
| `GET /api/documents/{id}/comments` | `TeacherCommentDto[]` |
| `GET /api/documents/{id}/download?version={integer}` | Файл; без `version` — текущая версия |
| `GET /api/documents/{id}/preview?version={integer}` | Файл для просмотра; без `version` — текущая версия |
| `POST /api/documents/{id}/generate` | `{templateId:null\|uuid}`; `GenerateDocumentResponse {document,warnings}` |
| `POST /api/documents/{id}/versions` | `multipart/form-data`, поле `file`; `DocumentDetailResponse` |
| `PUT /api/documents/{id}/content` | `{content:string}`; `DocumentDetailResponse` |
| `POST /api/documents/{id}/submit` | Без тела; `DocumentDetailResponse` |
| `DELETE /api/documents/{id}` | Мягкое удаление; `204`; разрешено для `submitted/returned` |
| `GET /api/document-templates?participantId={uuid}` | `DocumentTemplateDto[]`; необязательный контекст практики |
| `GET /api/document-templates/{id}/download` | Файл DOCX |
| `GET /api/notifications` | `NotificationDto[]` студента |
| `POST /api/notifications/{id}/read` | Без тела; `NotificationDto` |
| `POST /api/notifications/read-all` | Без тела; `{updated:number}` |

Swagger доступен только при `ASPNETCORE_ENVIRONMENT=Development`:
`GET /swagger/v1/swagger.json`, UI `/swagger`.
Это служебные URL, не отдельные бизнес-методы.

Файлы DOCX/PDF проверяются по содержимому; ограничение загрузки 10 МБ.
Ошибки: `400` неверный вход, `404` объект не найден/не виден студенту,
`409` конфликт состояния, `413` большой файл, `415` неподдерживаемый файл.
Ответ ошибки содержит `detail` либо ProblemDetails; нельзя полагаться на один
полностью одинаковый формат всех старых эндпоинтов.

### Ключевые ответы

`DocumentDetailResponse`: `id,name,typeCode,typeName,status,statusLabel,content,
updatedAt,teacherComment,versions,canGenerate,canUpload,canSubmit,previewUrl,
downloadUrl,canDelete,comments,printStatus,printStatusLabel,isRequired,dueDate,stageId,stageName`.

`InternshipDetailResponse`: `participantId,practiceName,practiceType,practiceCode,
practiceKind,practiceIndex,moduleId,moduleCode,moduleName,specialtyCode,specialtyName,
dateStart,dateEnd,organization,collegeSupervisor,organizationSupervisor,status,
statusLabel,progressPercent,stagesTotal,stagesCompleted,stagesInProgress,stagesProblem,
plannedHours,completedHours,documentsTotal,documentsAccepted,documentsOutstanding,
currentStage,stages,otherDocuments,assignment,assessment`.

`AssignmentDto`: `id,title,instructorContent,requirements,templateVersion,assignedAt,
completedTasks,acquiredSkills,didacticUnits,reportUpdatedAt,reportSubmittedAt,canEditReport`.

В текущем `ProblemStageDto.stageId` находится ID документа для перехода на его
карточку, несмотря на имя поля. Не используйте его как `PracticeStage.Id`.
В текущем workspace списки документов в этапах не отфильтрованы по этапу;
`otherDocuments` используется UI как общий список документов практики.

## 5. HTTP-заглушки обмена на стороне студента: реализованы

Маршруты ниже **отключены по умолчанию**. Включение:
`IntegrationStubs__Enabled=true` в окружении процесса Student API.
Они доступны без авторизации, поэтому допустимы только на изолированном тестовом
сервере. Это входящие адаптеры, а не вызовы настоящего Teacher/Academic API.
Изменения сохраняются в студенческой БД и видны после обновления UI.

| Метод | Назначение | Успех |
|---|---|---|
| `GET /api/integration-stubs/catalog` | `{mode:"stub",practices:[...stages],participants:[...]}` с существующими ID | `200` |
| `PUT /api/integration-stubs/academic/practices/{practiceId}/plan` | План учебной части, описание в `apiforuchebka.md` | `204` |
| `PUT /api/integration-stubs/teacher/participants/{participantId}/progress` | Статус практики, текущий этап и фактические часы | `204` |
| `POST /api/integration-stubs/teacher/documents/{documentId}/review` | Проверка текущей версии документа | `204` |

Пример полного снимка прогресса; UUID необходимо взять из `/catalog`:

```json
{
  "status": "inProgress",
  "currentStageId": "33333333-3333-4333-8333-333333333333",
  "stages": [
    {"stageId":"11111111-1111-4111-8111-111111111111","status":"completed","completedHours":36},
    {"stageId":"22222222-2222-4222-8222-222222222222","status":"completed","completedHours":36},
    {"stageId":"33333333-3333-4333-8333-333333333333","status":"inProgress","completedHours":18}
  ]
}
```

Проверяются принадлежность этапов, полный набор без дублей и диапазон часов.
Для `notStarted` все этапы не начаты с нулевыми часами, для `completed` все
завершены, для `inProgress` выбран существующий текущий этап `inProgress`.
Одна практика группы имеет один `Practice.Status`: заглушка синхронизирует
его копии у участников этой практики, но фактические часы меняет только у
указанного студента. Между разными практиками уникальность текущей не обеспечивается.
Это ограничение тестового контракта, которое нужно согласовать для production.

Пример проверки документа:

```json
{"versionNumber":1,"decision":"return","authorName":"Иванов П. П.","comment":"Исправьте оформление отчёта."}
```

`decision`: `accept` либо `return`; при возврате комментарий обязателен.
Документ должен иметь статус `submitted`, версия должна совпадать с текущей.
Иначе `409`; неверный вход `400`; отсутствующий/удалённый документ `404`.
Проверка создаёт `TeacherComment` и меняет статус через `DocumentStatusPolicy`.
Повторный POST после смены статуса даёт `409`, не считается доставленным повтором.
Сейчас нет outbox, eventId, аудита пользователя, ETag и защиты конкурентной проверки:
это **не готовый производственный шлюз**.

На повторном запуске сидер больше не перезаписывает существующие демоданные.
Принудительная старая нормализация: `Demo__RefreshExistingData=true` (может
перезаписать решения интеграции; не использовать с реальными данными).
Если этапов нет, workspace возвращает пустой список, а не вычисляет фиктивный этап/половину часов.

Демо-комментарии могут иметь будущие даты (например, март 2027): при сортировке
по `createdAt` такой старый fixture окажется выше сегодняшнего комментария.
Новая проверка всё равно сохраняется в `comments`, но краткий `teacherComment`
может показывать будущую запись. Для интеграционных данных нужны реальные даты.

## 6. Какие API уже запрашивает Teacher UI

Основание: `teacher-frontend/src/lib/api.ts`. Методы ниже вызываются клиентом;
наличие в этом списке **не подтверждает реализацию внешнего Staff API**.
Базовый префикс `/api/v1`. Списки Staff API ожидаются как
`{items:[],page,pageSize,total}`; сейчас клиент часто берёт лишь `pageSize=100`,
полноценную пагинацию нужно добавить при подключении больших наборов.

| Метод | Путь | Вход / назначение |
|---|---|---|
| POST | `/auth/login` | Учетные данные; proxy сохраняет `accessToken` в httpOnly cookie |
| POST | `/auth/logout` | Реализован самим Next proxy, удаляет cookie |
| GET | `/auth/me` | `{id,email,displayName,role,teacherId}` |
| GET | `/teachers/{id}` | Профиль преподавателя |
| GET | `/practices?pageSize=100` | Практики преподавателя |
| GET | `/practices/{id}` | Карточка/этапы; текущий клиент использует как detail и как raw practice, формат надо унифицировать |
| GET | `/practices/{id}/participants?pageSize=100` | Студенты практики, организация, сводка документов |
| GET | `/participants/{id}` | Участник, этапы, задания, оценка |
| GET | `/groups/{id}` | Название группы |
| GET | `/practice-types/{id}` | Вид практики |
| GET | `/documents?participantId={id}&pageSize=100` | Документы участников |
| GET | `/documents/{id}` | `{document,versions,reviews,statusLabel,allowedActions}` |
| GET | `/documents/{id}/versions/{versionId}/download` | Байты версии |
| POST | `/documents/{id}/review` | `{decision:"accept"\|"return",comment?}` |
| GET | `/tasks?participantId={id}&pageSize=100` | Задачи студента |
| GET | `/tasks?overdue=true&pageSize=10` | Просроченные задачи для dashboard |
| POST | `/tasks` | `{participantId,title,description?,deadline?}` |
| POST | `/task-assignments` | `{title,description?,deadline,mode:groups|students|practice,stageId?,groupIds?,participantIds?}` -> `{created,assignmentId}`; ?????? ??????: ????????? ?????, ????????? ???????? ??? ??? ????????/????. ????????? ????? ?????????????. (?????? ???????????? unified frontend mock) |
| PATCH | `/tasks/{id}` | `{teacherComment}` |
| POST | `/tasks/{id}/review` | `{decision:"accept"\|"return",comment?}` |
| PUT | `/participants/{id}/assessment` | `{grade,result,comment?,assessedAt?}` |
| PATCH | `/participants/{id}/stages/{stageId}` | `{status:"completed"}` |
| GET | `/dashboard/upcoming-deadlines` | `{tasks:[],practices:[]}` |

### Убранные локальные имитации успеха

Клиент теперь делает HTTP-запросы для следующих недостающих контрактов:

| Метод | Путь | Ожидаемый результат настоящего сервиса |
|---|---|---|
| GET | `/notifications` | `TeacherNotificationItem[]` |
| POST | `/notifications/{id}/read` | `{ok:true}` после сохранения |
| POST | `/notifications/read-all` | `{ok:true}` после сохранения |
| POST | `/documents/{id}/comments` | `TeacherCommentDto`; тело `{kind,summary,fullText?,versionNumber?}` |
| PATCH | `/tasks/{id}/status` | `{ok:true}`; тело `{status}` |

Для тестирования без этих Staff API включить **на сервере Teacher UI**
`STAFF_API_STUBS=true`. Proxy отдаёт fixture только для GET уведомлений;
записи возвращают `501` с понятным `detail`, а не ложное подтверждение сохранения.
Заголовок `X-API-Mode: stub`, `Cache-Control: no-store`. Заглушка статична,
ничего не синхронизирует и не подменяет работающие review/assessment API.
Без флага запрос передаётся реальному Staff API; его `404/501` остаётся ошибкой.
Dashboard для отсутствующего API уведомлений показывает пустой список, не fixture;
другие ошибки запроса не скрываются.

## 7. Дополнительные API преподавателя: предлагаются, не реализованы здесь

| Метод | Путь `/api/v1/...` | Тело / результат |
|---|---|---|
| GET | `/dashboard` | Готовая серверная сводка по преподавателю вместо агрегации сотен запросов в UI |
| PATCH | `/practices/{id}/status` | `{status:"notStarted"\|"inProgress"\|"completed"}` |
| PUT | `/participants/{id}/progress` | Полный `TeacherProgressInput`, включая фактические часы |
| PUT | `/participants/{id}/placement` | `{organizationId,externalSupervisorName,externalSupervisorPosition,externalSupervisorPhone}` |
| GET/POST | `/assignment-templates` | Фильтры `curriculumPracticeId,practiceTypeId`; создание новой версии шаблона |
| POST | `/participants/{id}/assignment` | `{templateId}`; создаёт неизменяемый снимок задания |
| GET | `/participants/{id}/assignment` | Содержимое выданного задания и отчёт студента |
| POST | `/participants/{id}/assignment/report/review` | `{decision,comment}`; для возврата требуется расширить текущую модель отчёта |
| GET | `/participants/{id}/diary` | Дневник студента |
| PATCH | `/diary-entries/{id}/review` | `{supervisorMark}` |
| PATCH | `/documents/{id}/print-status` | `{printStatus:"notSubmitted"\|"submitted"\|"accepted"\|"returned"}` |
| PATCH | `/documents/{id}/deadline` | `{dueDate:"2027-03-14"}` либо `null` |
| GET | `/document-types` | Справочник типов, правила обязательности |

Для review добавить `versionNumber`/ETag, чтобы преподаватель не принял уже
заменённую версию. Итоговая `Assessment` не должна автоматически завершать
практику: статус — отдельное явное действие преподавателя.

Статусы Student API: document `notUploaded,draft,submitted,returned,accepted`;
print `notSubmitted,submitted,accepted,returned`; stage `notStarted,inProgress,completed`;
participant `assigned,notStarted,inProgress,completed,failed`;
assessment `notAssessed,passed,failed`; task `assigned,inProgress,submitted,accepted,returned`.
В Teacher UI встречается `notRequired` для печати — в enum студента его нет,
поэтому этот временный UI-default нельзя отправлять студенту как состояние печати.

## 8. Исходящие вызовы студента: реализованы

| Отправитель -> получатель | Запрос | Когда |
|---|---|---|
| Student -> Academic | `GET /api/v1/students/{studentId}/academic-snapshot` | Перед студенческими бизнес-запросами |
| Student -> Teacher | `GET /api/v1/students/{studentId}/teaching-snapshot` | Перед студенческими бизнес-запросами |
| Student -> Teacher | `POST /api/v1/student-events` | Фоновая доставка сохранённых студенческих изменений |

Локальные `/health`, Swagger, уведомления студента и тестовые
`/api/integration-stubs/*` не запускают обновление проекции. Файлы и версии
студента остаются в его файловом хранилище. Снимки обновляют данные в локальной
БД; старые студенческие DTO и адреса frontend не изменены.

### Конфигурация

По умолчанию в `appsettings.json` для обоих клиентов `Mode=Stub`.
`ExternalApiStubHandler` получает HTTP-сообщения от тех же typed HttpClient,
формирует JSON из локальных демоданных и подтверждает тестовые события `202`.
Это **не сетевой вызов** и не настоящий преподавательский backend: подтверждение
от заглушки означает только тестовую доставку. Заглушка явно пишет `STUB` в лог.

Для настоящих сетевых вызовов задать в окружении Student API:

```text
ExternalApis__Academic__Mode=Http
ExternalApis__Academic__BaseUrl=http://academic-api:8080/
ExternalApis__Academic__BearerToken=<service-token>
ExternalApis__Teacher__Mode=Http
ExternalApis__Teacher__BaseUrl=http://teacher-api:8080/
ExternalApis__Teacher__BearerToken=<service-token>
```

Режимы независимы: можно подключить только один сервис, оставив второй `Stub`.
BearerToken необязателен для локальных тестов; секреты не хранить в репозитории.
Для Docker Compose соответствующие переменные `.env`: `ACADEMIC_API_MODE`,
`ACADEMIC_API_URL`, `ACADEMIC_API_TOKEN`, `TEACHER_API_MODE`, `TEACHER_API_URL`,
`TEACHER_API_TOKEN` (см. `.env.example`). После изменения пересоздать backend.
В `Http` нет скрытого fallback в заглушку. Таймаут вызова — 10 секунд;
ошибка чтения/JSON/HTTP внешнего сервиса превращается в `502` для frontend.
Это выбор в пользу актуальных состояний перед проверкой прав на изменение документа.

### Снимок учебной части

Точный контракт: `AcademicStudentSnapshot` в `Contracts/ExternalApiContracts.cs`:
`{studentId,profile,practices}`. `profile` содержит исходные части ФИО, падежи,
контакты и учебные реквизиты; `practices` — существующие назначения и их план.
Подробности в `apiforuchebka.md`. Фактические часы и статусы в этот контракт не входят.

### Снимок преподавателя

`TeacherStudentSnapshot {studentId,participants:[TeacherParticipantState]}`.
Каждый участник содержит:

```text
participantId, status, currentStageId,
stages:[{stageId,status,completedHours}],
organization:{name,address,phone,email,inn,contactPerson},
collegeSupervisor:{id,lastName,firstName,middleName,position,phone},
organizationSupervisor:{fullName,position,phone},
assignment:AssignmentDto|null,
assessment:AssessmentInfo|null,
tasks:TaskItem[],
documents:[{id,versionNumber,status,printStatus,dueDate,comments:TeacherCommentDto[]}]
```

Сохраняются статусы и фактические часы, руководители, место практики, тексты
преподавательского задания, задачи, оценка, сроки и комментарии. Студенческие
поля отчёта, его даты отправки, содержимое документов и файлы снимок не затирает.
Решение `accepted/returned` применяется через `DocumentStatusPolicy` только к
локальному `submitted` с совпадающей текущей `versionNumber`. Старый снимок
не возвращает новую студенческую версию в состояние старой проверки.
Комментарии добавляются по устойчивому UUID без повторного создания.

### Исходящие студенческие события

После успешных POST/PUT/DELETE документов, отчёта и дневника middleware сохраняет
`StudentChangeEvent` **в одной транзакции** с изменением предметных данных:

```json
{
  "eventId":"aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
  "studentId":"00000000-0000-0000-0000-000000000001",
  "kind":"StudentDiaryUpdated",
  "resource":"/api/practices/11111111-1111-4111-8111-111111111111/diary",
  "occurredAt":"2026-12-07T15:00:00Z",
  "payload":[{"id":"22222222-2222-4222-8222-222222222222","date":"2026-12-07","workDescription":"Работа","supervisorMark":null}]
}
```

Виды: `StudentDocumentVersionUploaded`, `StudentDocumentSubmitted`,
`StudentDocumentDeleted`, `StudentDocumentContentUpdated`, `StudentDiaryUpdated`,
`StudentAssignmentReportUpdated`, `StudentAssignmentReportSubmitted`.
`payload` — JSON успешного ответа студенческого endpoint. При генерации это
`{document,warnings}`, при загрузке/submit/content — `DocumentDetailResponse`,
при удалении без тела — `{}`; ID берётся из `resource`. `resource` — путь, не URL.
Ссылки версий в payload также относительные: Teacher API должен знать адрес
Student API и иметь право скачать конкретный файл. Автоматической пересылки
байтов документа в Teacher API пока нет.

Успешный ответ студенту имеет `X-Teacher-Delivery: queued`. Это подтверждение
локального сохранения и постановки в очередь, **не** завершения внешней доставки.
При `4xx/5xx` студенческой операции событие не создаётся.

`StudentOutboxDispatcher` читает `student_outbox_messages` каждые 5 секунд,
передаёт событие в Teacher API и `Idempotency-Key: {eventId}`. Ошибки остаются
в очереди с `Attempts,LastError,NextAttemptAt`; задержка повтора растёт до 300 секунд.
Неуспешное раннее событие блокирует последующие, чтобы не менять их порядок.
Receiver должен сохранять `eventId` и дедуплицировать повторы: процесс может
остановиться после принятия события внешним API, но до записи `DeliveredAt`.
Для нескольких экземпляров Student API нужна дополнительная блокировка/lease
доставщика; сейчас предусмотрен один dispatcher процесса и at-least-once доставка.

### Ограничения текущей интеграции

- Снимки используют уже существующие локальные UUID назначений, групп и этапов.
  Новый учебный план/участник требует предварительного импорта; несовпадение ID
  даёт `502`, а не молчаливое смешивание данных двух студентов.
- Нет revision/ETag снимков и защиты от запоздавшего снимка прогресса.
- Новые документы и версии DOCX-шаблонов не импортируются этим снимком;
  метаданные/файлы шаблонов остаются локальными до реализации отдельного импорта.
- Старый внешний Staff API должен реализовать указанные snapshot/event-пути
  или adapter; совпадение его старого префикса `/api/v1` недостаточно.
- Входящие тестовые методы раздела 5 сохранены для изменения DB-backed mock,
  но они **не заменяют** исходящие вызовы раздела 8.

## 9. Проверка реализации

Скрипт `scripts/test-integration-stubs.ps1` проверяет настоящий HTTP и сохранение
в БД: корректировку плана, отказ на неверных часах/чужих этапах, запись прогресса,
отказ на устаревшей версии, возврат документа, сохранение комментария и повторный POST.
Запускать **только на отдельной одноразовой БД** с начальным демосидом: тест меняет
фактические статусы и часы, не предназначен для вашей рабочей демобазы.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-integration-stubs.ps1 -BaseUrl http://127.0.0.1:5082
```

Для процесса API на тестовом порту задаются отдельная `ConnectionStrings__Default`,
`ASPNETCORE_URLS` и `IntegrationStubs__Enabled=true`. Для Teacher UI флаг
`STAFF_API_STUBS=true` задаётся отдельно, не включает студенческие заглушки.
Оба флага по умолчанию отсутствуют/выключены; compose их автоматически не включает.

`scripts/mock-external-apis.mjs` — отдельный тестовый HTTP peer для режима `Http`.
При старте он экспортирует снимки из тестового Student API с
`IntegrationStubs__Enabled=true` (`SNAPSHOT_SOURCE`, по умолчанию порт 5082),
меняет имя на `ExternalApiTest`, фактические часы текущего этапа на `7` и слушает
`PORT` (по умолчанию 5084). Использовать только с одноразовой БД.
Тестовые управляющие пути: `GET /test-state`,
`POST /test-fail-reads?enabled=true|false`,
`POST /test-fail-events?enabled=true|false`. Они позволяют проверить реальные
исходящие GET/POST, отсутствие fallback, повторную доставку и устойчивые eventId.
