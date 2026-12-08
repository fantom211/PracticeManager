# API учебной части и интеграция со студенческим кабинетом

## Нужные API

### Учебная часть уже есть в Staff backend

Проверены исходники `C:/dev/opencode/teacher/PracticeManager`: учебная часть
реализована там же, что преподаватель, через роль `admin`. Отдельный сервер
Academic API для чтения существующих справочников и плана не требуется.
Добавлен режим студенческого клиента `Staff`, который обращается к этим маршрутам:

| Существующий Staff API | Что используется студентом |
|---|---|
| `GET /api/v1/students/{id}` | Части ФИО, падежи, номер студента, контакты, groupId |
| `GET /api/v1/groups/{id}` | Название, специальность, годы набора/выпуска |
| `GET /api/v1/specialties/{id}` | Код и название специальности |
| `GET /api/v1/curriculum-plans?specialtyId=...&admissionYear=...` | Планы специальности и набора, с обработкой всех страниц |
| `GET /api/v1/curriculum-plans/{id}/practices` | Строки плана, ПМ, курс и семестр |
| `GET /api/v1/professional-modules/{id}` | Код и название ПМ |
| `GET /api/v1/practice-types/{id}` | Вид практики |
| `GET /api/v1/participants/{id}` | Подтверждение принадлежности практики студенту |
| `GET /api/v1/practices/{id}` | Фактический экземпляр практики, часы, сроки и произвольный список этапов |

Создание/редактирование учебных планов уже реализовано в `CurriculumController`,
справочников — в `ReferenceController`, назначений — в `PracticesController`.
Ниже по документу предлагаемые CRUD следует читать как проект frontend-контракта,
а не утверждение, что таких функций в существующем Staff нет. Реальные имена
путей — `curriculum-plans`, не предлагаемые ранее `curricula`.

### Отсутствующие данные и необходимые доработки

| Нужный API / поле | Предлагаемая доработка | Заглушка сейчас |
|---|---|---|
| Плановые часы этапа | Добавить `plannedHours` в `GET /api/v1/practices/{id}` / `GET /practices/{id}/stages`, поддержку записи в план | Явный массив `plannedHours` в BindingsJson; длина по фактическому числу этапов, сумма равна Hours практики |
| Курс/семестр конкретного этапа, если отличаются от строки плана | Добавить `course,semester` в PracticeStage DTO | Пока используются доступные курс практики/строки и семестр строки учебного плана |
| Матрица требований к студенческим документам | `GET /api/v1/practice-types/{id}/document-requirements` с `documentTypeId,isRequired,order,stageOrder` | Локальные демотребования; существующая таблица требований Staff не имеет публичного endpoint |
| Полноценные студенческие DOCX-шаблоны | Расширить существующий `/api/v1/document-templates` для `report,diary,individual-plan,...` и применимости | Локальные студенческие шаблоны; текущий Staff Create/Update разрешает только `contract,direction` |
| Надёжное сопоставление межсервисных UUID | Общие ID или реестр соответствий / защищённый импорт назначений | Явный BindingsJson; ФИО и похожие названия для сопоставления не используются |

API списка/скачивания DOCX в Staff **существует**: это не отсутствующий endpoint.
Проблема в разрешённых кодах, формате шаблонов и синхронизации студенческого
каталога. Пока не следует подменять шаблон отчёта шаблоном договора.

Плановые и выполненные часы не вычисляются из процентов, длительности или
статуса. Недостающие поля логируются как STUB в `MissingStaffApiStubs`.
Пример подключения и формат BindingsJson находятся в разделе «Нужные API»
файла `apiforprepod.md`. Для обоих клиентов используется один Staff URL,
но режимы можно включать независимо. Аутентификация — существующий
`POST /api/v1/auth/login` или настроенный Bearer-токен.

### Уточнённое правило учебного плана

**Учебная часть задаёт состав практик в каждом ПМ и список этапов каждой практики.**
Нет требования «две практики на ПМ» или «три этапа на практику». Преподаватель
и студент видят этот план; преподаватель задаёт факт прохождения.
Адаптер получает весь список этапов из Staff, без обрезки до трёх.
Изменение числа этапов поддерживается локальной проекцией и тестовым plan API;
удалённый из плана этап архивируется, его документы не удаляются.
Количество практик в интерфейсе также определяется данными, не константой.

Новые, ещё не сопоставленные практики требуют импорта/сопоставления назначений:
режим Staff не создаёт произвольные назначения по похожему имени. Полный массовый
импорт справочников и новых практик пока остаётся отдельной задачей.

Статус документа: инвентаризация существующей модели и предлагаемый контракт
будущего Academic API. Полный реестр **всех действующих Student API**, форматы
документов, ограничения и API преподавателя находятся в
[apiforprepod.md](apiforprepod.md#4-полный-реестр-действующих-student-api).

## 1. Границы системы

Student API работает на `http://127.0.0.1:5080`, Student UI — на порту `3000`.
Student API теперь вызывает typed-клиент учебной части перед бизнес-запросами.
Пока настоящего сервиса нет, `Mode=Stub` обрабатывает его HTTP-сообщения внутри
процесса, возвращая JSON из демоданных. Начальные планы и назначения по-прежнему
создаются сидером, но дальнейшее чтение внешних данных проходит через API-клиент.
При `Mode=Http` тот же клиент обращается к указанному сетевому сервису.

Отдельного frontend учебной части в репозитории не обнаружено. `teacher-frontend`
не является его полноценной заменой: это преподавательский клиент к `/api/v1/*`.
Внешний Staff API в compose имеет отдельную БД, не общую со студентом.
Все `/api/v1/...` ниже — **предлагаемые методы Academic API**, если явно не
сказано «реализован student stub». Их нельзя вызывать на порту `5080` как готовые CRUD.

## 2. Владение данными

| Область | Ответственный |
|---|---|
| Специальности, группы, студенты, преподаватели | Учебная часть |
| Учебный план, ПМ, виды практик, часы, семестры, сроки этапов | Учебная часть |
| Запуск практики группы, назначение руководителей, зачисление участников | Учебная часть |
| Организации и распределение мест | Учебная часть; согласовать право преподавателя уточнять распределение |
| Шаблоны DOCX, состав обязательных документов | Учебная часть/методист |
| Фактический статус практики и этапов, часы, проверки, итоговая оценка | Преподаватель |
| Файлы студента, отчёт по заданию, содержание дневника | Студент |

Учебная часть планирует даты, но **не включает практику автоматически по дате**.
Текущая практика определяется `Practice.Status == inProgress`, который задаёт
преподаватель. Просрочка вычисляется по сроку как индикатор и не заменяет статус.

## 3. Сущности и связи

Все перечисленные сущности уже есть в `Domain/Entities/Entities.cs` Student API.
`id` — UUID. Связь внешнего ID с локальным должна быть согласована при импорте.

| Сущность | Поля кроме `id` | Связь / смысл |
|---|---|---|
| `Specialty` | `code,name` | Специальность |
| `StudentGroup` | `name,specialtyId,admissionYear,graduationYear` | Группа специальности |
| `Student` | `lastName,firstName,middleName,fullNameDative,fullNameGenitive,groupId,studentNumber,phone,email` | Студент; падежи ФИО нужны для DOCX |
| `Teacher` | `lastName,firstName,middleName,position,phone,email` | Руководитель от колледжа |
| `Organization` | `name,inn,ogrn,legalAddress,actualAddress,phone,email,contactPerson` | Место практики |
| `PracticeType` | `name,description` | Учебная / производственная; стабильного `code` в текущей сущности нет |
| `Curriculum` | `specialtyId,name,admissionYear,graduationYear` | Учебный план набора |
| `ProfessionalModule` | `curriculumId,code,name,order` | ПМ в учебном плане |
| `CurriculumPractice` | `professionalModuleId,practiceTypeId,name,course,semester,totalHours,order` | Плановая практика, не практика группы |
| `Practice` | `groupId,teacherId,practiceTypeId,professionalModuleId,curriculumPracticeId,name,professionalModule,course,hours,startDate,endDate,status,createdAt` | Реализация плана для конкретной группы |
| `PracticeStage` | `practiceId,order,name,description,course,semester,plannedStart,plannedEnd,plannedHours` | Три этапа практики |
| `PracticeParticipant` | `practiceId,studentId,organizationId,externalSupervisorName,externalSupervisorPosition,externalSupervisorPhone,currentStageId,status,result,progressPercent` | Назначение студента на практику |
| `DocumentType` | `code,name,description,generationEnabled` | Тип документа |
| `PracticeTypeDocumentType` | `practiceTypeId,documentTypeId,isRequired,order,stageOrder` | Набор требований по виду практики |
| `DocumentTemplate` | `code,documentTypeId,practiceTypeId,professionalModule,name,fileName,filePath,placeholdersJson,version,isActive,sha256,createdAt` | Версия DOCX-шаблона |

Дальнейшие сущности: `ParticipantStage`, `Task`, `AssignmentTemplate`,
`ParticipantAssignment`, `Document`, `DocumentVersion`, `TeacherComment`,
`DiaryEntry`, `Assessment`, `Notification` описаны в `apiforprepod.md`.

Основная цепочка:

```text
Specialty -> Curriculum -> ProfessionalModule -> CurriculumPractice
Specialty -> StudentGroup -> Student
CurriculumPractice + StudentGroup + Teacher -> Practice -> PracticeStage
Practice + Student + Organization -> PracticeParticipant
PracticeParticipant -> ParticipantStage / Document / DiaryEntry / Assignment / Assessment
```

### Обязательные бизнес-правила

- Состав и количество практик в каждом ПМ задаёт учебная часть; фиксированного количества нет.
- Индекс соответствует ПМ: `ПМ.01 -> УП01 / ПП01`.
- Состав, порядок и количество этапов каждой практики задаёт учебная часть; экранный код `УП01.1` и т. п.
- UUID этапа стабилен при изменении дат и часов: на него ссылаются документы и прогресс.
- Часы этапов суммарно равны часам практики; даты не выходят за её границы.
- Студент должен принадлежать назначенной группе; дубли участия не допускаются.
- Руководитель и тип практики должны существовать до создания практики.
- Изменение плана не должно стирать факт прохождения, файлы, оценки и отчёты.
- Снятие опубликованного назначения лучше оформлять архивированием, не каскадным удалением.

Не все правила обеспечены текущей схемой БД или тестовым API.
Например, `StudentGroup` не имеет `curriculumId`, а `CurriculumPractice` не имеет
отдельного стабильного поля `code/kind`; часть кодов сейчас выводится из названий.
Для полного Academic API эти связи/коды стоит добавить отдельной миграцией,
не использовать строковый разбор названий как промышленный контракт.

## 4. Предлагаемые API для frontend учебной части

Префикс отдельного Academic API: `/api/v1`. Операции ниже пока не реализованы
в Student API. Фронт должен работать с ними по HTTP, а не редактировать фикстуры.

| Метод | Путь | Тело / ответ |
|---|---|---|
| POST | `/auth/login` | Учетные данные -> сессия/токен |
| POST | `/auth/logout` | Завершение сессии |
| GET | `/auth/me` | Пользователь и права методиста/администратора |
| GET | `/dashboard` | Сводка: группы, неназначенные практики, незаполненные планы, ошибки импорта |
| GET/POST | `/specialties` | Поиск/создание `{code,name}` |
| GET/PUT | `/specialties/{id}` | Чтение/редактирование специальности |
| GET/POST | `/groups` | Фильтры `specialtyId,admissionYear,q`; тело `{name,specialtyId,admissionYear,graduationYear,curriculumId}`* |
| GET/PUT | `/groups/{id}` | Карточка/редактирование группы |
| GET/POST | `/students` | Фильтры `groupId,q`; тело полей `Student` |
| GET/PUT | `/students/{id}` | Карточка/исправление данных |
| GET/POST | `/teachers` | Поиск/создание полей `Teacher` |
| GET/PUT | `/teachers/{id}` | Карточка преподавателя |
| GET/POST | `/organizations` | Поиск по `inn,q`; создание полей `Organization` |
| GET/PUT | `/organizations/{id}` | Реквизиты и контакты организации |
| GET/POST | `/practice-types` | Справочник видов; предлагается `{code:"UP"\|"PP",name,description}`* |
| GET/POST | `/curricula` | Фильтры `specialtyId,admissionYear`; создание полей `Curriculum` |
| GET/PUT | `/curricula/{id}` | Карточка/редактирование плана |
| GET/POST | `/curricula/{id}/modules` | Создание `{code,name,order}` |
| PUT | `/modules/{id}` | Обновление `{code,name,order}` |
| GET/POST | `/modules/{id}/practices` | Плановые УП/ПП; `{practiceTypeId,name,course,semester,totalHours,order}` |
| PUT | `/curriculum-practices/{id}` | Изменение плановой практики |
| GET/POST | `/practices` | Фильтры `groupId,teacherId,curriculumPracticeId,status`; создать практику группы |
| GET/PUT | `/practices/{id}` | Плановые реквизиты; без самостоятельной смены фактического статуса |
| PUT | `/practices/{id}/stages` | Три этапа `{id,order,name,description,course,semester,plannedStart,plannedEnd,plannedHours}` |
| GET/POST | `/practices/{id}/participants` | Список/назначение `{studentId,organizationId,externalSupervisorName?,externalSupervisorPosition?,externalSupervisorPhone?}` |
| PUT | `/participants/{id}/placement` | Организация и внешний руководитель |
| GET/POST | `/document-types` | `{code,name,description,generationEnabled}` |
| PUT | `/practice-types/{id}/document-requirements` | `{items:[{documentTypeId,isRequired,order,stageOrder}]}` |
| GET/POST | `/document-templates` | Фильтры; загрузка DOCX + метаданные `multipart/form-data` |
| GET | `/document-templates/{id}` | Версия, SHA256, placeholders, применимость |
| GET | `/document-templates/{id}/download` | Байты DOCX |
| POST | `/document-templates/{id}/versions` | Новая версия файла, не перезапись старого |
| PATCH | `/document-templates/{id}/activation` | `{isActive}` |
| POST | `/curricula/{id}/validate` | Проверить комплектность ПМ/УП/ПП/этапов и часов, вернуть ошибки по полям |
| POST | `/curricula/{id}/publish` | Опубликовать проверенную ревизию и создать событие обмена |
| GET | `/integration-deliveries` | Ошибки/состояние доставки студентам и преподавателям |
| POST | `/integration-deliveries/{id}/retry` | Повторная доставка с тем же eventId |

`*` — предлагаемые поля, отсутствующие в текущей модели Student API.
Пути авторизации и формат сессии нужно согласовать с выбранным общим провайдером.

Пример создания практики группы (предлагаемый контракт):

```json
{
  "groupId": "11111111-1111-4111-8111-111111111111",
  "teacherId": "22222222-2222-4222-8222-222222222222",
  "curriculumPracticeId": "33333333-3333-4333-8333-333333333333",
  "name": "ПП02",
  "course": 3,
  "hours": 108,
  "startDate": "2027-02-01",
  "endDate": "2027-03-14"
}
```

Модуль и вид берутся из `curriculumPracticeId`; дублируемые поля при необходимости
проверяются на соответствие плану. Новая практика создаётся `notStarted`.
Формат списков рекомендуется `{items:[],page:1,pageSize:25,total:0}`; фильтры,
пагинация и сортировка выполняются сервером. Создание — `201` с ID, изменение —
`200` или `204`, конфликт версии — `409`, отсутствие прав — `403`.
Эти статусы — соглашение будущего сервиса, не описание всех текущих Student API.

## 5. Обмен с backend студента

### Исходящий запрос студента: реализован

```text
Student API -> Academic API:
GET /api/v1/students/{studentId}/academic-snapshot
```

Точный DTO — `AcademicStudentSnapshot` в `Contracts/ExternalApiContracts.cs`:

```text
{
  studentId,
  profile: {
    id,lastName,firstName,middleName,fullNameDative,fullNameGenitive,
    studentNumber,phone,email,groupId,groupName,admissionYear,graduationYear,
    specialtyId,specialtyCode,specialtyName
  },
  practices: [{
    participantId,practiceId,name,typeName,moduleCode,moduleName,startDate,endDate,hours,
    stages:[{id,order,name,course,semester,plannedStart,plannedEnd,plannedHours}]
  }]
}
```

Клиент по умолчанию работает с DB-backed HTTP-заглушкой, а не с отдельным сервером.
Чтобы подключить настоящий сервис, задать в окружении Student API:

```text
ExternalApis__Academic__Mode=Http
ExternalApis__Academic__BaseUrl=http://academic-api:8080/
ExternalApis__Academic__BearerToken=<service-token>
```

Режим преподавателя настраивается отдельно.
Для Docker Compose вместо настроек процесса можно задать `.env`:
`ACADEMIC_API_MODE=Http`, `ACADEMIC_API_URL`, `ACADEMIC_API_TOKEN`; для преподавателя
соответственно `TEACHER_API_MODE`, `TEACHER_API_URL`, `TEACHER_API_TOKEN`.

Оба клиента вызываются перед
студенческими бизнес-запросами; профиль, план и состояния преподавателя затем
обновляются в локальной проекции. Ошибка внешнего API возвращается как `502`;
таймаут 10 секунд, автоматической подмены Http -> Stub нет.
Исключения: health, Swagger, локальные уведомления и `/api/integration-stubs/*`.

Снимок работает с уже назначенными студенту локальными UUID: новые группы,
практики и этапы нужно предварительно импортировать. Неизвестные назначения
отклоняются; автоматического массового импорта справочников пока нет.
Состав документов и файлы DOCX-шаблонов пока остаются локальными: этот снимок
не заменяет предлагаемые ниже методы импорта требований/шаблонов.

Студенческие изменения отправляются преподавателю через `POST /api/v1/student-events`
и транзакционный outbox. В учебную часть они не дублируются, поскольку она не
владеет файлами студента и фактами проверки. Контракт, повторы и конфигурация
подробно описаны в разделе 8 `apiforprepod.md`.

### Реализованная тестовая точка входа

В Student API добавлены отключаемые заглушки:

```text
GET /api/integration-stubs/catalog
PUT /api/integration-stubs/academic/practices/{practiceId}/plan
```

Включение: `IntegrationStubs__Enabled=true` в окружении Student API. Без флага
маршруты не регистрируются (`404`). Каталог возвращает существующие UUID практик,
этапов и участников. Тестовый PUT обновляет **только существующий** план практики
группы, не создаёт учебный план, группы, студентов, практики или новые UUID этапов.
Он не является полноценным импортом всей учебной части.

Тело PUT:

```json
{
  "startDate": "2027-02-01",
  "endDate": "2027-03-14",
  "hours": 108,
  "stages": [
    {"id":"11111111-1111-4111-8111-111111111111","order":1,"name":"Этап 1","course":3,"semester":6,"plannedStart":"2027-02-01","plannedEnd":"2027-02-14","plannedHours":36},
    {"id":"22222222-2222-4222-8222-222222222222","order":2,"name":"Этап 2","course":3,"semester":6,"plannedStart":"2027-02-15","plannedEnd":"2027-02-28","plannedHours":36},
    {"id":"33333333-3333-4333-8333-333333333333","order":3,"name":"Этап 3","course":3,"semester":6,"plannedStart":"2027-03-01","plannedEnd":"2027-03-14","plannedHours":36}
  ]
}
```

UUID в примере условные: замените существующими из `/catalog`.
`plannedStart/plannedEnd` могут быть `null`. Успех — `204`; нет практики — `404`;
дубли порядка/ID, ID этапов другой практики, неверные сроки/часы — `400`; попытка уменьшить
плановые часы ниже уже выполненных — `409`. `status` этим методом не меняется.
Повтор одинакового PUT безопасен для данных, но защиты ревизий/конкуренции пока нет.

На старте сохранённые данные теперь не перезаписываются демосидером. Для намеренного
повторного заполнения есть `Demo__RefreshExistingData=true`; это режим нормализации
демо, а не синхронизация с учебной частью. При отсутствии этапов Student API
не создаёт фиктивный этап и не считает половину часов выполненными.

Тестовые методы не защищены и по умолчанию выключены. Не включать в публичной
сети. Для production заменить защищёнными `/api/integrations/academic/*`, добавить
сервисную авторизацию, аудит, eventId, revision и транзакционный импорт.

### Предлагаемый полноценный импорт: ещё не реализован

| Метод на Student API | Данные из учебной части |
|---|---|
| `PUT /api/integrations/academic/catalog` | Справочники `specialties,groups,students,teachers,organizations,practiceTypes` |
| `PUT /api/integrations/academic/curricula/{id}` | План, ПМ и плановые практики с устойчивыми ID |
| `PUT /api/integrations/academic/practices/{id}` | Практика группы, произвольный список этапов, руководитель, участники и распределение |
| `PUT /api/integrations/academic/document-requirements` | Матрица обязательных документов по виду практики |
| `PUT /api/integrations/academic/document-templates/{id}` | Метаданные/ревизия и защищённый источник файла + SHA256 |

Общий предлагаемый конверт:

```json
{
  "eventId": "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
  "source": "academic",
  "schemaVersion": 1,
  "aggregateId": "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
  "revision": 7,
  "occurredAt": "2027-01-15T10:00:00Z",
  "payload": {}
}
```

Сначала публикуются справочники, затем учебный план, затем практика группы и
участники, затем документы/шаблоны. Неизвестные зависимости не заменять
угадываемыми ID. Повторный `eventId` не создаёт дубликаты; более старая ревизия
не затирает новую. Отсутствующий элемент в частичном сообщении не означает удаление.

Учебная часть не должна передавать `completedHours`, решения проверки документов
или оценки в снимке плана: это данные преподавателя. Студенческие файлы и тексты
отчёта также не должны перезаписываться импортом справочников.

## 6. Что нужно frontend учебной части

1. Справочники групп, студентов, преподавателей, организаций с поиском и пагинацией.
2. Редактор учебного плана: специальность/набор, ПМ, произвольный состав практик.
3. Планирование практик групп: преподаватель, даты, произвольный состав этапов, сумма часов.
4. Распределение студентов и внешних руководителей.
5. Редактор требований и загрузка версий DOCX-шаблонов.
6. Проверка и публикация ревизии; отчёт об ошибках доставки и повторная отправка.

Не делать фронтовую генерацию UUID/часов/текущей практики вместо ответа API.
Пока сервиса нет, UI должен показывать явную недоступность API или работать с
отдельным HTTP mock-сервером; нельзя сообщать об успешном сохранении локальной
переменной. Аналогичный подход реализован для недостающих методов Teacher UI:
HTTP-заглушка записи возвращает `501`, а не ложный `ok:true`.

## 7. Оставшиеся ограничения текущего прототипа

- Реализована только тестовая коррекция существующего плана, не весь Academic CRUD.
- Исходящие чтения снимков и доставка студенческих событий реализованы;
  настоящие внешние сервисы пока не реализуют их принимающую сторону.
- Нет идентификации учебной части/преподавателя в Student API.
- Нет управления ревизиями учебного плана, архивированием и аудитом импорта.
- Нет отдельной модели срока документа в матрице требований: фактический срок — `Document.DueDate`.
- `DocumentTemplate.ProfessionalModule` сейчас строка, не FK на ПМ.
- Состав обязательных документов задан по виду практики; более точные правила
  по ПМ/конкретной плановой практике потребуют расширения контракта и модели.
- Групповое состояние `Practice.Status` и индивидуальный `ParticipantStage`
  нужно согласовать для отстающих/досрочно завершивших студентов.
- Правило «только одна текущая практика студента» не закреплено транзакционной
  проверкой между всеми практиками; это задача настоящего сервиса преподавателя.

## 8. Источники для разработчиков

- `backend/PracticeManager.Api/Program.cs` — регистрации, health, Swagger, конфигурация.
- `backend/PracticeManager.Api/Features/*` — фактические маршруты Student API.
- `backend/PracticeManager.Api/Features/Integrations/IntegrationStubEndpoints.cs` — реализованные тестовые входы.
- `backend/PracticeManager.Api/Services/ExternalApis/*` — исходящие клиенты, DB-backed HTTP transport stubs, обновление проекции и outbox-dispatcher.
- `backend/PracticeManager.Api/Contracts/ExternalApiContracts.cs` — точные DTO исходящего обмена.
- `backend/PracticeManager.Api/Contracts/IntegrationStubContracts.cs` — точные тела тестовых команд.
- `backend/PracticeManager.Api/Contracts/*` — DTO ответов студента.
- `backend/PracticeManager.Api/Domain/Entities/Entities.cs` — фактические сущности.
- `backend/PracticeManager.Api/Domain/Enums/Enums.cs` — допустимые статусы.
- `backend/PracticeManager.Api/Services/StudentWorkspaceService.cs` — проекция данных в UI.
- `frontend/src/lib/api.ts` — фактические запросы Student UI.
- `teacher-frontend/src/lib/api.ts` — ожидаемые запросы Teacher UI.
- `teacher-frontend/src/lib/staff-api-stubs.ts` — явный HTTP mock недостающих Staff API.
- `docker-compose.yml` — адреса, отдельные БД и внешний источник Staff API.
