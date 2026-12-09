# Единый frontend: передача backend-разработчику

## Уточнённая модель периодов практики

Эта секция заменяет прежние трактовки этапов и прав завершения ниже.
Этап `УП01.01` или `УП01.02` — отдельный период прохождения, а не
«Подготовка/Оформление/Защита». Он имеет собственные даты, часы, состояние,
требования и документы участников. Документ идентифицируется в контексте
`participantId + practiceStageId + documentTypeId`. Файлы и решения проверки
не переносятся в следующий период. Количество этапов не ограничено.

В mock прежние загрузки сохраняются в своём периоде (при отсутствии привязки —
в текущем этапе участника); в других периодах создаются независимые требования
без копирования файлов. Для новых этапов комплект выбирается отдельно через UI.
Код отображения: УП/ПП + номер ПМ + точка + номер этапа минимум из двух цифр.

Начало отмечает преподаватель. Преподаватель не отменяет и не завершает этап:
он отправляет запрос учебной части. Только учебная часть подтверждает завершение
или возвращает запрос к ведению. Даты не переключают состояния автоматически.
Практика поддерживает основную `groupId` и дополнительные `groupIds`.

Дополнительные frontend-контракты (все реализованы только в mock):

| Метод | Путь `/api/v1/...` | Контракт |
|---|---|---|
| GET | `workspace` | `{practices,stages,participants,documents,groups,teachers,practiceTypes,documentTypes,requirements}`; только доступные сотруднику данные |
| POST | `stage-periods/{id}/lifecycle` | `{action: start/requestCompletion/complete/decline}`; проверять права и текущее состояние |
| POST | `stage-periods/{id}/requirements` | `{documentTypeId,dueDate,isRequired}`; создать независимые документы участников |
| DELETE | `stage-periods/{id}/requirements/{requirementId}` | Исключить требование, только если ещё нет загрузок и этап не завершён |
| POST | `document-batches` | `{documents:[{id,versionId}],decision:accept/return,comment}`; атомарно, только актуальные submitted, обязательная причина возврата >= 5 символов |
| GET/POST | `practice-templates` | Список / multipart `file,stageId`; название берётся из имени файла, публикуется сразу |
| GET | `shared-templates` | Опубликованные шаблоны для студенческого списка |
| GET | `shared-templates/{id}` | Файл опубликованного шаблона |

В `workspace` документы дополнены `studentName,groupId,practiceId,
professionalModule,stageCode,stageStatus`. Этапы дополнены `code,status,
completionRequestedAt,completionRequestedBy`. Запрос завершения создаёт
уведомление учебной части. Обзор считает текущие этапы, а просрочки берёт только
из сроков документов, не заданий; сданные на проверку работы не считаются
просроченными из-за задержки преподавателя.

`PracticeWorkspace` реализует путь ПМ → УП/ПП → этап → студенты; `DocumentsWorkspace`
реализует категории документов, фильтры, массовые решения и публикацию шаблонов.
Студенческий `/templates` дополнительно читает опубликованные Staff-шаблоны.
В mock этот каталог открыт так же, как существующий демо-кабинет студента.
В настоящем backend обязательно авторизовать студента и отбирать шаблоны по его
назначениям. Привязка UUID Staff и Student API должна выполняться backend/адаптером;
frontend не предполагает совпадение идентификаторов двух демобаз.
HTTP-режим не подменяет отсутствующие методы mock-ответами: пока готовый backend
их не реализует, он должен вернуть явную ошибку. ASP.NET backend не изменён.

Регрессия: `node scripts/test-staff-frontend.mjs` при работающем frontend на 3100
(или `STAFF_UI_TEST_URL`). На чистом mock дополнительно проверяется атомарная
массовая проверка. Тест создаёт демозаписи; запускать на отдельном mock-хранилище,
не на настоящем HTTP backend.

## Архитектура

Приложение `frontend` обслуживает все кабинеты одним Next.js-сервером:

- Студент: `/dashboard`, `/internships`, `/documents`, остальные прежние адреса.
- Вход сотрудников: `/staff/login`.
- Преподаватель и учебная часть: `/staff/*`, набор функций определяется ролью.

Студенческие запросы `/api/*` продолжают идти в Student API. Запросы сотрудников
идут через `/api/staff/*`. Серверный proxy сопоставляет их с `/api/v1/*` Staff API.
Внешние ASP.NET backend преподавателя и учебной части этой работой не изменялись.
Папка `teacher-frontend` сохранена как прежний прототип; её сервис в compose
переведён в профиль `legacy-teacher-ui`, запускать второй frontend не требуется.

## Запуск

```powershell
cd frontend
npm ci
npm run dev
```

По умолчанию сотрудники работают с `STAFF_FRONTEND_API_MODE=mock`.
Демо-учётные записи: `teacher@example.com / Teacher123!`,
`admin@example.com / Admin123!`. На экране входа можно выбрать демо-учётную запись.
Пароли публичные и предназначены только для разработки.

Docker: `docker compose up -d --build frontend`, общий адрес `http://127.0.0.1:3000`.
В Docker mock-данные сохраняются в томе `staff_frontend_data`.
Локально файл по умолчанию `.next/cache/staff-demo.json`.
Загрузки, сессии, изменения и журнал действий сохраняются между перезапусками
при сохранении этого файла. Mock рассчитан на один процесс, не на production.

## Переключение на настоящий backend

Окружение процесса frontend:

```dotenv
STAFF_FRONTEND_API_MODE=http
STAFF_BACKEND_URL=http://127.0.0.1:5081
```

В compose задать те же переменные в `.env`; для контейнеров URL обычно
`http://teacher-api:8080`. Пересоздать frontend. Изменять страницы не нужно.
Режимы не смешиваются: при `http` ошибки настоящего API не подменяются mock.

JWT хранится в httpOnly cookie `practice_staff_session`, отправляется backend
как `Authorization: Bearer`. Cookie не доступна клиентскому JavaScript.
На localhost Secure не устанавливается; при HTTPS устанавливается.
Права проверяются mock-сервисом сейчас и должны проверяться настоящим backend,
даже если пользователь вручную вызывает API или открывает чужую карточку.

Важно: это frontend-прототип. Mock хранит демопароли и файлы в JSON и не является
реализацией production-аутентификации или файлового сервиса. Не публиковать его
с реальными персональными данными. При подключении готового backend требуется
полноценная серверная проверка сессии, прав, загрузок и бизнес-правил.

## Рабочие разделы

| Область | Преподаватель | Учебная часть |
|---|---|---|
| Обзор | Свои практики, работы на проверке, сроки | Все практики, распределение и проверки |
| Практики | Просмотр, начало/завершение | Создание, реквизиты, статусы, этапы |
| Участники | Свои студенты, прогресс и часы | Назначение, организация, внешний руководитель, снятие назначения |
| Документы | Версии, просмотр PDF/DOCX, приём/возврат, комментарий, срок, печать | Те же операции по всем практикам |
| Задания | Индивидуальные и групповые, проверка | Те же операции |
| Дневник | Просмотр и отметка руководителя | Те же операции |
| Задание на практику | Выдача, просмотр отчёта и его проверка | Те же операции |
| Итоги | Оценка студента | Оценки всех студентов |
| Учебные планы | Нет | Редактор строк, публикация, XLSX preview/confirm |
| Справочники | Организации в своих практиках, чтение | Студенты, группы, преподаватели, специальности, ПМ, виды практик/документов |
| Договоры | Нет | Реквизиты, переходы статуса, файлы, связь с практиками, mock-генерация PDF |
| Шаблоны | Нет | Метаданные, загрузка DOCX, активация и mock-проверка наличия файла |
| Отчёты | По своим данным | По всем данным, CSV |
| Настройки/аудит | Нет | Колледж, журнал изменений |
| Профиль | Учётная запись, смена пароля | Учётная запись, смена пароля |

Практики и этапы — массивы произвольной длины, состав определяет учебная часть.
Нет ограничения «две практики на ПМ» или «три этапа». В демоданных есть практики
с двумя и четырьмя этапами. Задание `Task` и отдельное задание на практику
`ParticipantAssignment` не смешиваются.

## Базовый API-контракт

JSON — camelCase, UUID — строки, даты — `YYYY-MM-DD`, время — ISO 8601.
Списки: `{items: Row[], page: number, pageSize: number, total: number}`.
Поддерживаемые фильтры списков: `search,status,groupId,teacherId,practiceId,
participantId,organizationId,specialtyId,page,pageSize`.
Карточки могут возвращать плоскую запись или обёртку `practice`, `participant`,
`document`, `organization`, `plan`, `template` — `recordFrom` их нормализует.

Ошибки: `{detail:string,status?:number}` или ProblemDetails с `detail`.
Ожидаются `400/401/403/404/409/413/415`. Ошибка должна обозначать отсутствие
сохранения; не возвращать `ok:true`, если функция ещё не реализована.
Для удаления без ответа поддерживается `204`.

## Endpoints, используемые frontend

Все пути ниже относительны `/api/v1` настоящего backend.
Проверенный ранее Staff API реализует часть методов. Это целевой контракт
frontend, а не утверждение, что уже готов весь перечисленный backend.

| Метод | Путь | Назначение |
|---|---|---|
| POST | `/auth/login` | `{email,password}` -> `{accessToken,user}` |
| GET | `/auth/me` | `{id,email,displayName,role,teacherId}` |
| POST | `/auth/logout` | Сброс cookie выполняется proxy |
| POST | `/auth/change-password` | `{currentPassword,newPassword}` |
| GET | `/lookups` | Объект справочников-массивов для select, включая participants с отображаемым name |
| GET | `/dashboard` | `{practices,participants,reviewQueue,returned,missingPlacements,deadlines}` |
| GET/POST | `/{resource}` | Список/создание |
| GET/PATCH/DELETE | `/{resource}/{id}` | Карточка/обновление/удаление |
| POST | `/practices/{id}/status` | `{status}` |
| GET/POST | `/practices/{id}/stages` | Список/создание произвольного этапа |
| PATCH/DELETE | `/practices/{id}/stages/{stageId}` | Редактирование/удаление |
| GET/POST | `/practices/{id}/participants` | Список/назначение `{studentId,organizationId,...}` |
| DELETE | `/practices/{id}/participants/{participantId}` | Снятие назначения |
| GET/PATCH | `/participants/{id}` | `{participant,practice,stages,assessment}` / распределение |
| PATCH | `/participants/{id}/stages/{stageId}` | `{status,completedHours}` |
| GET | `/participants/{id}/documents` | Документы студента |
| GET | `/participants/{id}/tasks` | Задания студента |
| GET | `/participants/{id}/diary` | Записи дневника |
| PATCH | `/diary/{id}` | `{supervisorMark}` |
| GET/POST | `/participants/{id}/assignment` | Отдельное задание на практику |
| POST | `/participants/{id}/assignment/review` | `{decision,comment}` |
| GET/PUT | `/participants/{id}/assessment` | `{grade,result,assessedAt,comment}` |
| POST | `/task-assignments` | `{title,description?,deadline,mode:groups|students|practice,stageId?,groupIds?,participantIds?}` -> `{created,assignmentId}`. ?????? ?????: ????????? ????? ?????????????, ????????? ???????? (????? ?? ??? ? UI) ??? ??? ????????/????. ????????? ?????? ?????????????. |
| POST | `/tasks/group` | Legacy-?????????????: ?????? ???? ?????????? ????? ????????. ???????????? `/task-assignments`. |
| POST | `/tasks/{id}/review` | `{decision:"accept"\|"return",comment}` |
| GET | `/documents/{id}` | `{document,versions,reviews}` |
| POST | `/documents/{id}/review` | `{decision,comment,versionId}`; отклонить устаревшую версию |
| POST | `/documents/{id}/comments` | `{summary}` |
| PATCH | `/documents/{id}/deadline` | `{dueDate}` |
| PATCH | `/documents/{id}/print-status` | `{printStatus}` |
| POST | `/documents/{id}/versions` | multipart `file` |
| GET | `/documents/{id}/versions/{versionId}/download` | Байты версии с Content-Type |
| GET/POST | `/curriculum-plans/{id}/practices` | Строки плана |
| PATCH/DELETE | `/curriculum-plans/{id}/practices/{rowId}` | Изменение/удаление строки |
| GET | `/curriculum-plans/import-template` | XLSX-шаблон |
| POST | `/curriculum-plans/import/preview` | multipart `file` -> `{rows,errors:string[],token}` |
| POST | `/curriculum-plans/{id}/import/confirm` | `{token}` -> `{imported}` |
| POST | `/contracts/{id}/status` | `{status}` |
| POST | `/contracts/{id}/generate` | Генерация файла договора |
| GET/POST | `/contracts/{id}/files` | Файлы / multipart `file` |
| GET/DELETE | `/contracts/{id}/files/{fileId}` | Удаление: DELETE; скачивание через суффикс `/download` |
| GET/POST/DELETE | `/contracts/{id}/practices[/{practiceId}]` | Связи с практиками |
| GET/PUT | `/contracts/{id}/participants` | Список/замена студентов договора (`participantIds`) |
| GET | `/organizations/{id}/contracts` | Карточка организации и её договоры |
| GET | `/teachers/{id}/practices` | Карточка преподавателя и его практики |
| GET | `/students/{id}/practices` | Карточка студента и его участия |
| GET/POST | `/document-templates/{id}/files` | Файлы / multipart `file` |
| GET | `/document-templates/{id}/files/{fileId}/download` | Скачать файл |
| DELETE | `/document-templates/{id}/files/{fileId}` | Удалить файл |
| POST | `/document-templates/{id}/activate` | Переключить публикацию шаблона |
| POST | `/document-templates/{id}/validate` | `{valid:boolean,issues:string[]}` |
| GET | `/reports/{name}` | Табличный отчёт |
| GET | `/reports/{name}/export` | CSV UTF-8 |
| GET/PATCH | `/settings/college` | Реквизиты колледжа |
| GET | `/audit-logs` | Журнал действий |
| GET | `/notifications` | Уведомления текущего сотрудника |
| POST | `/notifications/{id}/read`, `/notifications/read-all` | Отметки прочтения |

`resource`: practices, students, groups, teachers, specialties, organizations,
professional-modules, practice-types, document-types, curriculum-plans, tasks,
practice-catalog, document-requirements,
documents (read-only generic CRUD), contracts, document-templates, notifications,
audit-logs. Поля форм перечислены в `apps/student-web/src/lib/staff/model.ts`.
Названия отчётов: practice-summary, missing-documents, placements, assessments.

## Новые элементы интерфейса (декабрь 2026)

- Карточка организации показывает все реквизиты: полное/краткое наименование,
  ОГРН/ОГРНИП, ОКПО, ОКВЭД, сайт, почтовый адрес, контактное лицо, реквизиты
  руководителя и руководителя практики, а также список договоров организации
  (`GET /organizations/{id}/contracts`).
- Карточка преподавателя показывает Telegram, WhatsApp и ВКонтакте, а также
  практики преподавателя (`GET /teachers/{id}/practices`).
- Карточка студента показывает практики и участия (`GET /students/{id}/practices`).
- В разделе «Группы» группы раскрываются по одной или все сразу; каждая строка
  студента ведёт в его карточку.
- Таблицы с переходом в карточку кликабельны целиком, включая ячейки с документами
  и ФИО, а не только текст ссылки.
- В списке студентов периода практики подсказка с документами открывается справа
  от курсора; строка студента целиком ведёт в карточку участника.
- Строки документов, у которых документ сдан и бумажный экземпляр сдан/принят,
  выделяются зелёным в таблицах документов и в подсказке.
- Создание договора: номер по умолчанию формируется как ДДММГГ (например,
  `091226`), его можно изменить вручную; выбираются организация, практика и
  студенты практики чекбоксами. Поиск договоров идёт по номеру, ИНН и названию
  организации.
- В настройках колледжа можно менять тип колледжа и вести дополнительный список
  колледжей. Список колледжей хранится в mock; для `http`-режима его нужно
  согласовать с backend (сейчас backend хранит одну запись `CollegeSettings`).

## Что согласовать с backend

- `/lookups` и агрегированный `/dashboard` — frontend-контракт. Можно реализовать
  агрегацию на backend или добавить отдельный адаптер на стороне frontend proxy.
- Текущий Staff допускает изменение состояния практики только admin, а целевой
  сценарий преподавателя включает начало/завершение своей практики: согласовать права.
- Добавить реальные часы этапов, сроки, печатные статусы и проверки отчёта по
  отдельному заданию. В прежнем backend не все эти поля/операции существуют.
- Согласовать форму назначения: UI отправляет `studentId`, прежний Staff ожидает
  `studentIds`; нужен адаптер или поддержка обоих вариантов.
- Согласовать файлы шаблонов: mock имеет `/files`, прежний Staff — прямую загрузку
  metadata+file при создании и `/download` при чтении.
- Поддержать проверку `versionId`: старый Staff review не проверяет переданную
  версию, что допускает проверку уже заменённого файла.
- Согласовать XLSX preview/confirm DTO. Mock валидирует шаблон и сохраняет одноразовый
  preview token на 30 минут; настоящий backend должен делать это самостоятельно.
- Генерация договора в mock создаёт демонстрационный PDF, не юридически значимый
  DOCX по реквизитам. Проверка шаблона в mock проверяет наличие файла, не все placeholders.
- Mock кабинета сотрудников не синхронизирует Student API: это независимый набор
  тестовых данных. Реальный обмен между backend описан в apiforstudent.md.

## Файлы для разработчика

- `apps/student-web/src/app/staff` — страницы и адаптивные стили.
- `apps/student-web/src/components/staff` — оболочка, формы, таблицы и рабочие карточки.
- `apps/student-web/src/lib/staff/model.ts` — типы, ресурсы, поля, русские названия.
- `apps/student-web/src/lib/staff/client.ts` — общий HTTP-клиент.
- `apps/student-web/src/app/api/staff/[...path]/route.ts` — mock/http proxy и cookie.
- `apps/student-web/src/lib/staff/mock-api.ts` — временные API-операции и права.
- `apps/student-web/src/lib/staff/mock-store.ts` — демоданные и сохранение JSON.
- `apps/student-web/src/lib/staff/workbook.ts` — XLSX-шаблон/предпросмотр.

## Проверки и ограничения

Команды: `npm run lint`, `npx tsc --noEmit`, `npm run build` в `apps/student-web`.
Нельзя использовать публичные демо-пароли и mock-сессии в production.
В дереве ExcelJS остаются moderate предупреждения npm audit (glob/archiver/uuid);
critical предупреждение cross-spawn устранено совместимым `npm audit fix`.
Не делать `npm audit fix --force`: предлагается несовместимый откат ExcelJS.
До production либо заменить XLSX-обработку настоящим backend, либо обновить
безопасные зависимости с отдельными тестами импорта и выгрузки.
