# Доработки по описаниям Student / Teacher / Academic

Дата: 07.12.2026. Основание: `apiforstudent.md`, `apiforprepod.md`, `apiforuchebka.md`
из предоставленных пользователем файлов. Изменения выполнены в Staff, а не в отсутствующем
здесь репозитории Student API. Фронтенд не добавляется.

## Структура Visual Studio

Структура соответствует примерам `C:\Users\user\source\repos\WebApplication1` и
`WebApplication2`: файл решения находится в корне, проекты лежат рядом с ним.
В веб-проекте сохранены `Controllers`, `Properties/launchSettings.json`, `Program.cs`,
`appsettings.json`. Проекты Application, Domain и Infrastructure остаются библиотеками C#,
поскольку это разделение зависимостей ASP.NET, а не структура Node.js.

```text
PracticeManager.Staff.sln
PracticeManager.Staff.Api/
PracticeManager.Staff.Application/
PracticeManager.Staff.Domain/
PracticeManager.Staff.Infrastructure/
PracticeManager.Staff.UnitTests/
PracticeManager.Staff.IntegrationTests/
PracticeManager.Staff.Tools/
docs/
templates/
storage/
```

В решении больше нет виртуальных папок `src`, `tests`, `tools`. Исправлены ProjectReference,
пути конфигурации хранилища/шаблонов и команды документации. Миграции не удалены.

## Реализованные Контракты

Все маршруты ниже имеют префикс `/api/v1`. Кроме `student-events`, доступ требует обычного
JWT staff. Преподаватель видит только участников своих практик. Административные операции
планирования доступны только `admin`.

| Пробел из описаний | Реализация |
|---|---|
| Плановые часы, курс и семестр этапа | `PracticeStage.plannedHours,course,semester`; GET практики и этапов |
| Переменное количество этапов | `PUT /practices/{id}/stages` с `{stages:[...]}`; без фиксированного числа; новые практики не получают фиктивных этапов |
| Сохранность истории этапов | Удалённые этапы архивируются (`isArchived`), строки факта и ссылки документов остаются |
| Проверка полного плана этапов | Уникальные UUID/порядок, принадлежность практике, сумма часов, сроки внутри практики, запрет уменьшения ниже факта |
| Фактические часы | `ParticipantStage.completedHours`; `PUT /participants/{id}/progress` |
| Статус от преподавателя | Существующий `POST /practices/{id}/status` разрешает своему teacher переходы в `active` и `completed`; остальные административные переходы не открыты |
| Одна текущая практика студента | В новой операции прогресса проверяется другой `inProgress`; транзакционная блокировка по студенту сериализует параллельные записи |
| Распределение | `PUT /participants/{id}/placement` с организацией и внешним руководителем |
| Матрица документов | `GET/PUT /practice-types/{id}/document-requirements` с `documentTypeId,isRequired,order,stageOrder` |
| Каталог студенческих DOCX | Коды `report,diary,individual-plan,characteristic` разрешены для хранения и скачивания; генерация в Staff не добавлена |
| Версии шаблона | `POST /document-templates/{id}/versions`; файл создаётся новой строкой, старый не перезаписывается |
| Активность шаблона | `PATCH /document-templates/{id}/activation` с `{isActive}` |
| Задание на практику | `GET/POST /assignment-templates`, `POST /participants/{id}/assignment`, `GET /participants/{id}/assignment` |
| Неизменяемый снимок задания | Копируются title/content/requirements/version; повторная выдача тому же участнику возвращает `409` |
| Отчёт по заданию | События Updated/Submitted сохраняют отчёт; `POST /participants/{id}/assignment/report/review` принимает/возвращает |
| Комментарии без решения | `GET/POST /documents/{id}/comments`; автор берётся из JWT, не из тела запроса |
| Срок сдачи | `PATCH /documents/{id}/deadline` с `{dueDate}`; `null` снимает срок |
| Печатный статус | `PATCH /documents/{id}/print-status`; `notSubmitted,submitted,accepted,returned`; `notRequired` отклоняется |
| Проверка конкретной версии | Существующий `POST /documents/{id}/review` принимает необязательный `versionNumber`; несовпадение даёт `409` |
| Проверка дневника | `PATCH /diary-entries/{id}/review` с `{supervisorMark}` |
| Статус оперативной задачи | `PATCH /tasks/{id}/status`; решения accept/return остаются в `/review` |
| Уведомления преподавателя | `GET /notifications`, `POST /notifications/{id}/read`, `POST /notifications/read-all`; отдельная таблица, не уведомления студента |
| Приём студенческих изменений | `POST /student-events`; сервисный токен, проверка владельца ресурса, транзакция, receipt по eventId, дедупликация |
| Версии файлов в событиях | Скачивается конкретный номер версии, проверяется SHA256, файл сохраняется в Staff; совпадение номера без совпадения байтов не считается совпадением версии |

## Примеры Тел

Полный план этапов (UUID новых этапов задаёт клиент плана; существующие UUID сохраняются):

```json
{
  "stages": [
    {"id":"11111111-1111-4111-8111-111111111111","order":1,"name":"Подготовка","course":3,"semester":6,"plannedStart":"2027-03-01","plannedEnd":"2027-03-07","plannedHours":36},
    {"id":"22222222-2222-4222-8222-222222222222","order":2,"name":"Выполнение работ","course":3,"semester":6,"plannedStart":"2027-03-08","plannedEnd":"2027-03-14","plannedHours":72}
  ]
}
```

Сумма должна совпадать с `Practice.hours`. Плановые и фактические часы не выводятся из процентов.
У старых этапов часы остаются `null`, пока учебная часть явно не задаст план; значение не выдумывается.

```json
{
  "status":"inProgress",
  "currentStageId":"22222222-2222-4222-8222-222222222222",
  "stages":[
    {"stageId":"11111111-1111-4111-8111-111111111111","status":"completed","completedHours":36},
    {"stageId":"22222222-2222-4222-8222-222222222222","status":"inProgress","completedHours":7}
  ]
}
```

## Настройка Событий

Задайте окружение процесса Staff, не добавляя секреты в appsettings:

```powershell
$env:Integrations__Student__BearerToken='<секрет входящих событий>'
$env:Integrations__Student__BaseUrl='http://127.0.0.1:5080/'
$env:Integrations__Student__FileBearerToken='<токен скачивания, если нужен>'
```

Отправитель передаёт `Authorization: Bearer <секрет входящих событий>` и
`Idempotency-Key: <eventId>`. Без настройки интеграции ответ `503`; неправильный токен `401`.
Обычный JWT преподавателя не заменяет этот сервисный секрет.

Поддержаны все семь видов `StudentChangeEvent` из документов. Ответ `202` выдаётся после
завершения транзакции с изменениями и receipt. Повтор того же eventId возвращает `202` с
`duplicate:true`; другой payload с тем же eventId получает `409`. Ошибка скачивания файла
не подтверждается как успех. Для upload поддерживаются и `DocumentDetailResponse`, и
обёртка `{document,warnings}`. Ссылка файла должна указывать `/api/documents/{id}/download?version=N`
на настроенном Student API; редиректы запрещены. supervisorMark из студенческого события игнорируется.

## Что Не Подменяется Реализацией Staff

- Режим `Staff` студенческого адаптера использует существующие CRUD. Согласно уточнённым
  разделам «Нужные API», отдельные academic/teaching-snapshot endpoints для этого режима не нужны.
  Старый `Mode=Http` без snapshot API не объявляется совместимым.
- Внешний Student API отсутствует в этом рабочем каталоге. Его production-авторизация,
  импорт новых назначений, приём academic catalog/curricula/practices и защищённое скачивание
  файлов требуют изменений именно в том репозитории, а не создания одноимённых заглушек здесь.
- Используются согласованные UUID. Неизвестный документ/участник события получает `404`;
  автоматическое сопоставление по ФИО или имени группы не выполняется. Если БД используют
  разные UUID, отправитель должен применить явное сопоставление до доставки события.
- Предлагаемые в описаниях `/curricula`, публикация ревизий и исходящая очередь academic-import
  не заменяют существующий `/curriculum-plans`. Протокол получателя помечен в исходных описаниях
  как будущий, поэтому фиктивные доставки и кнопки с ложным успехом не добавлены.
- Совместимость проверена HTTP-тестами Staff и тестовым клиентом скачивания. Полный сетевой
  прогон с отдельным Student API не выполнен: его исходники и запущенный процесс не предоставлены.

## Проверка

`dotnet build PracticeManager.Staff.sln --no-restore` и `dotnet test PracticeManager.Staff.sln`.
Новые сценарии: `PracticeManager.Staff.IntegrationTests/TeachingIntegrationTests.cs`.
Тесты используют отдельную PostgreSQL-базу. Исправлено раннее захватывание connection string,
чтобы WebApplicationFactory не использовала рабочую БД вместо тестовой.
