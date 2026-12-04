# PracticeManager — портал практики (студент + преподаватель)

Прототип информационной системы управления производственной практикой.
Состоит из:

- **студенческий кабинет** — ASP.NET Core 8 Minimal API (PostgreSQL, EF Core, OpenXML) + Next.js 16 App Router;
- **кабинет преподавателя** — отдельный Next.js фронтенд (`teacher-frontend/`) и Staff API (`PracticeManager.Staff.Api`, исходники в `../teacher/PracticeManager`).

В студенческом кабинете авторизация намеренно отсутствует (всегда один демо-студент).
Кабинет преподавателя использует JWT-вход Staff API (роль `teacher`).

## Порты (Docker Compose)

| Сервис | URL |
|---|---|
| **Студенческий фронтенд** | **http://localhost:3000** |
| Студенческий API | http://localhost:5080/api |
| **Фронтенд преподавателя** | **http://localhost:3001** |
| Teacher API (Staff API) | http://localhost:5081/api/v1 |
| Swagger Teacher API | http://localhost:5081/swagger |

Порты можно изменить в `.env` (`FRONTEND_PORT`, `BACKEND_PORT`,
`TEACHER_FRONTEND_PORT`, `TEACHER_BACKEND_PORT`).

## Что реализовано

Студенческий кабинет (только роль студента):

- **Личный кабинет** — сводка по активным практикам, ближайшие сроки, уведомления, проблемные этапы, невыполненные требования, история завершённых практик, переход к академическому прогрессу.
- **Мои практики** — динамические группы по профессиональным модулям из учебного плана (без хардкода ПМ.01–ПМ.04), список практик, детальная страница практики.
- **Детали практики** — организация (адрес, телефон, email, контактное лицо; телефон отображается отдельным полем и не подставляется), руководители, сроки, статус, этапы с плановыми/выполненными часами, документы внутри этапов, задание, оценка.
- **Задания** — задания по практикам, версия шаблона задания, поля отчёта студента (выполненные задачи, приобретённые навыки, дидактические единицы), сохранение черновика и отправка отчёта до фиксации.
- **Невыполненные требования** — отображаются только при наличии реальных требований; ссылка на практику/документ, без дублирования карточек документов.
- **Академический прогресс** — фактические показатели по практикам, этапам, документам, часам и невыполненным требованиям.
- **Документы** — живут внутри практик/этапов; отдельного пункта навигации нет, но страницы документа/заполнения/скачивания сохранены. Два независимых статуса: электронная проверка и печать/физическая сдача. Студент не может менять принятие/физическую сдачу.
- **Уведомления, профиль, шаблоны, старые задания практики** — сохранены как рабочие маршруты.

## Требования

Для запуска через Docker (рекомендуется для демонстрации):

- Docker Desktop (Windows/macOS) или Docker Engine с Docker Compose v2;
- свободные порты `3000`, `5080`, `3001`, `5081` (можно изменить в `.env`);
- рядом с репозиторием должен лежать исходный код Staff API:
  `../teacher/PracticeManager` (папка `C:\dev\opencode\teacher\PracticeManager`).

Для локальной разработки без Docker:

- .NET SDK 8+ (проверено на SDK 10.0.403 с рантаймом 8.0.33);
- Node.js 20.9+ (проверено на Node 22 и 24);
- PostgreSQL 16+;
- Python 3.10+ — только для пересборки/проверки DOCX-шаблонов (`python-docx`).

## Быстрый старт через Docker

```bash
git clone https://github.com/fantom211/PracticeManager.git PracticeManager
cd PracticeManager
docker compose up --build -d
```

Откройте:

- **http://localhost:3000** — кабинет студента (`/` → `/dashboard`);
- **http://localhost:3001** — кабинет преподавателя (`/` → `/teacher/dashboard`, при отсутствии входа — `/login`).

Вход преподавателя (демо-учётка Staff API): **teacher@example.com** / **Teacher123!**

При первом запуске Docker скачает образы, соберёт оба backend и оба frontend,
создаст PostgreSQL, применит миграции EF Core и заполнит демо-данные.
Teacher API автоматически применяет свои миграции через EF `migrations bundle`
перед стартом.

```bash
docker compose ps
docker compose logs -f backend
docker compose logs -f teacher-api
docker compose down          # сохранить данные
docker compose down -v       # полный сброс
```

> В compose два независимых PostgreSQL-сервиса: `db` (студенческий backend) и
> `teacher-db` (Staff API). Это вынужденно: миграции обоих backend создают
> одинаковые таблицы (`students`, `practices`, `documents`, …), поэтому они не
> могут владеть одной физической базой. Наружу базы не публикуются.

## Локальная разработка без Docker

```bash
# 1. PostgreSQL 16+ на localhost:5432, БД practice_portal
# 2. Скопируйте пример локальных настроек и укажите свой пароль
cd backend/PracticeManager.Api
cp appsettings.Development.example.json appsettings.Development.json

# 3. Backend — http://localhost:5080
dotnet run

# 4. Frontend — http://localhost:3000 (в отдельном терминале)
cd frontend
npm install
npm run dev
```

`appsettings.Development.json` добавлен в `.gitignore`. Backend при старте
применяет миграции EF Core и идемпотентно дополняет демо-данные.

Frontend проксирует `/api/:path*` на backend. Адрес backend задаётся `BACKEND_URL`
(по умолчанию `http://localhost:5080`).

### Адреса

| Сервис | URL |
|---|---|
| Студенческий frontend | http://localhost:3000 (`/` → `/dashboard`) |
| Студенческий backend | http://localhost:5080/api |
| Student API health | http://localhost:5080/health |
| Student API Swagger | http://localhost:5080/swagger (только Development) |
| Фронтенд преподавателя | http://localhost:3001 (`/` → `/teacher/dashboard`) |
| Teacher API | http://localhost:5081/api/v1 |
| Teacher API Swagger | http://localhost:5081/swagger |
| PostgreSQL в Docker | `db:5432` и `teacher-db:5432`, наружу не публикуются |

## Демо-данные

- Студент: **Иванов Максим Сергеевич**, группа **ИС-21**, специальность **09.02.07**, студенческий билет **ИС-21-001**.
- Учебный план: **09.02.07 ИС-21 (2024)** с модулями **ПМ.01**, **ПМ.02**, **ПМ.03**.
- Текущая практика: **ПМ.02 Производственная практика (по профилю специальности)**, 01.03.2027 — 14.03.2027, ООО «Альфа» (`+7 (495) 123-45-67`), статус «В процессе», 4 этапа, 144 плановых часа.
- Завершённая практика: **ПМ.01 Учебная практика**, 01.10.2026 — 14.10.2026, ООО «Бета», оценка **5 (отлично)**.
- Завершённая практика: **ПМ.03 Производственная практика (преддипломная)**, 01.04.2027 — 14.04.2027, ООО «Гамма», оценка **4 (хорошо)**, есть возвращённый документ.
- Обязательные документы по практике: титульный лист, индивидуальное задание, отзыв/оценка. Для текущей ПМ.02 также сохранены legacy-документы (отчёт, дневник, характеристика) для совместимости.
- Независимые статусы документов: электронная проверка (`NotUploaded/Draft/Submitted/Returned/Accepted`) и печать/физическая сдача (`NotRequired/Required/Submitted/Accepted/Returned`).
- Задания практик: шаблоны привязаны к типу практики, снапшот задания сохраняется в участии студента; отчёт студента редактируется до отправки.
- Уведомления: есть непрочитанное уведомление со ссылкой на документ.

## API

Базовый путь `/api`; JSON в camelCase, перечисления строками, ошибки — `ProblemDetails`.

### Workspace / студент

| Метод | Путь | Назначение |
|---|---|---|
| GET | `/api/dashboard` | Сводка личного кабинета |
| GET | `/api/internships` | Практики, сгруппированные по модулям |
| GET | `/api/internships/{participantId}` | Детали практики, этапы, документы, задание |
| PUT | `/api/internships/{participantId}/assignment/report` | Сохранить отчёт студента по заданию |
| POST | `/api/internships/{participantId}/assignment/report/submit` | Отправить отчёт по заданию |
| GET | `/api/assignments` | Список заданий по практикам |
| GET | `/api/outstanding` | Невыполненные требования |
| GET | `/api/progress` | Академический прогресс |

### Совместимые/существующие endpoints

| Метод | Путь | Назначение |
|---|---|---|
| GET | `/api/me` | Профиль студента |
| GET | `/api/practices` | Текущая и прошлые практики (legacy) |
| GET | `/api/practices/current` | Текущая практика (legacy) |
| GET | `/api/practices/{participantId}` | Детали практики (legacy) |
| GET | `/api/practices/{participantId}/tasks` | Задания практики |
| GET | `/api/practices/{participantId}/diary` | Записи дневника |
| PUT | `/api/practices/{participantId}/diary` | Полная замена записей дневника |
| GET | `/api/documents?status=&participantId=` | Список документов |
| GET | `/api/documents/{id}` | Документ с версиями, комментариями, print/required полями |
| DELETE | `/api/documents/{id}` | Мягкое удаление документа со статусом `Returned` |
| GET | `/api/documents/{id}/comments` | Комментарии преподавателя |
| GET | `/api/documents/{id}/download?version=` | Скачивание версии |
| GET | `/api/documents/{id}/preview?version=` | Встроенный предпросмотр |
| POST | `/api/documents/{id}/generate` | Генерация из шаблона |
| POST | `/api/documents/{id}/versions` | Загрузка новой версии |
| PUT | `/api/documents/{id}/content` | Сохранение текста |
| POST | `/api/documents/{id}/submit` | Отправка на проверку |
| GET | `/api/document-templates` | Активные шаблоны |
| GET | `/api/document-templates/{id}/download` | Скачивание шаблона |
| GET | `/api/tasks` | Все задания студента |
| GET | `/api/notifications` | Уведомления |
| POST | `/api/notifications/{id}/read` | Отметить прочитанным |
| POST | `/api/notifications/read-all` | Отметить все прочитанными |
| GET | `/health` | Проверка доступности |

Переходы электронного статуса документа: `NotUploaded/Draft/Returned` → генерация/загрузка → `Draft` → отправка → `Submitted`; `Submitted` → `Accepted` или `Returned`. Недопустимые переходы возвращают `409 Conflict`. Статус печати/физической сдачи студентом не изменяется.

## Экраны студента

- `/dashboard` — личный кабинет: активные практики, сроки, уведомления, проблемные этапы, невыполненные требования, история практик.
- `/internships` — практики по профессиональным модулям.
- `/internships/[participantId]` — детали практики: организация, руководители, этапы, часы, документы по этапам, задание, оценка.
- `/assignments` — задания и отчёт студента по практике.
- `/requirements` — невыполненные требования (пункт навигации виден только при наличии требований).
- `/progress` — академический прогресс.
- `/documents/[id]` и `/documents/[id]/fill` — просмотр/заполнение документа (сохранены).
- `/documents`, `/templates`, `/tasks`, `/notifications`, `/profile`, `/practice` — сохранённые рабочие маршруты.

## Кабинет преподавателя

Отдельное приложение в `teacher-frontend/`, интегрированное с реальным
**PracticeManager.Staff.Api** из `../teacher/PracticeManager`.

- **URL:** http://localhost:3001 (Docker) или http://localhost:3100 при локальном запуске.
- **Вход:** `teacher@example.com` / `Teacher123!` (демо-учётка Staff API).
- **Аутентификация:** JWT Staff API. Токен хранится в httpOnly-cookie `teacher_token`;
  same-origin прокси `teacher-frontend/src/app/api/[...path]/route.ts` подставляет
  `Authorization: Bearer` и проксирует запросы к `teacher-api:8080`.
- **Backend:** http://localhost:5081 (`/api/v1`, Swagger `/swagger`).

Экраны:

- `/teacher/dashboard` — рабочий стол: практики, документы на проверке, проблемные этапы, сроки;
- `/teacher/practices` — практики преподавателя; `/teacher/practices/{id}` — карточка практики;
- `/teacher/practices/{id}/students` — студенты; `/teacher/practices/{id}/students/{participantId}` — карточка студента (этапы, задания, аттестация);
- `/teacher/documents` — документы; `/teacher/documents/{id}` — проверка, версии, история, приём/возврат;
- `/teacher/assignments` — задания; `/teacher/notifications`, `/teacher/progress`, `/teacher/profile`.

Что уже работает через реальный API: дашборд, практики, участники, этапы,
документы и проверка (`accept`/`return`), задания (`review`, комментарий),
аттестация, профиль. Отсутствующие в Staff API функции — заглушки, их контракты
описаны в [`apiforback.md`](apiforback.md) (уведомления преподавателя,
произвольные комментарии к документам, смена статуса задания и др.).

Локальный запуск без Docker (Staff API на `http://localhost:5081`):

```bash
cd teacher-frontend
npm install
npm run dev -- --webpack   # http://localhost:3000 (или -p 3100 при занятом порту)
```

Если `node_modules` — junction на `../frontend/node_modules`, используйте
`--webpack`: Turbopack требует собственный `node_modules` внутри проекта.

## Модель данных (ключевые изменения)

Новые сущности/связи:

- `Curriculum` → `ProfessionalModule` → `CurriculumPractice` — учебный план и привязка практик.
- `AssignmentTemplate` → `ParticipantAssignment` — шаблон задания по типу практики и неизменяемый снапшот для участия.
- `PracticeTypeDocumentType` — обязательные типы документов по типу практики и этапу.
- `PracticeStage.PlannedHours`, `ParticipantStage.CompletedHours`.
- `Document.PrintStatus`, `Document.IsRequired`, `Document.PracticeStageId`.
- `DocumentType.GenerationEnabled`.

Миграция: `20261203211133_StudentWorkspaceModel` (применяется автоматически при старте).

## Проверки

```bash
# Backend
cd backend
dotnet build PracticeManager.Api/PracticeManager.Api.csproj -c Debug
dotnet test PracticeManager.Tests/PracticeManager.Tests.csproj
cd ..

# DOCX
python tools/verify_docx.py

# Frontend
cd frontend
npm run build
npm run lint
```

Ручной smoke-test после запуска:

1. Откройте `http://localhost:3000` → редирект на `/dashboard`.
2. Проверьте личный кабинет: активная практика, ближайшие сроки, уведомления, проблемные этапы, история практик, переход к прогрессу.
3. Откройте `Мои практики` → вкладки модулей формируются из данных; откройте ПМ.02.
4. На деталях ПМ.02 проверьте: телефон организации отдельным полем, этапы с часами/сроками/статусами, документы внутри этапов, два статуса документа.
5. Откройте `Задания` → заполните и сохраните отчёт студента; отправка недоступна после фиксации (поведение API).
6. Откройте `Невыполненные требования` → элементы ведут на практику/документ.
7. Откройте `Академический прогресс` → только фактические показатели.
8. Откройте документ, проверьте предпросмотр/скачивание/загрузку версии/отправку на проверку; статус печати студент не меняет.
9. Проверьте `/notifications`, `/profile`, `/templates`, `/tasks`.

## Известные ограничения

- Студенческий кабинет работает без аутентификации; кабинет преподавателя использует JWT Staff API.
- Teacher API — отдельный сервис из `../teacher/PracticeManager` (не входит в этот репозиторий); Docker-сборка требует эту папку рядом.
- Уведомления преподавателя, произвольные комментарии к документам и часть агрегатов — заглушки фронтенда, см. `apiforback.md`.
- Базы студенческого и преподавательского backend раздельные (конфликт миграций), поэтому данные между кабинетами не синхронизируются.
- Статусы печати/физической сдачи и принятия документов управляются не студентом (в прототипе задаются данными/seed/будущими ролями).
- PDF принимается только как загруженная версия; генерируются DOCX.
- Демо-даты фиксированы (март–апрель 2027), поэтому «просрочено/скоро» зависит от текущей даты.
- Хранилище файлов — локальная папка `backend/PracticeManager.Api/Storage/documents` или Docker volume `storage` (у преподавателя — `teacher_storage`).
- В средах с включённым Windows Smart App Control запуск свежесобранных локальных `.dll` через `dotnet`/`dotnet test` может блокироваться; в этом случае используйте Docker/CI или доверенную среду выполнения.
