# API для кабинета преподавателя (teacher-frontend)

Фронтенд преподавателя (`teacher-frontend/`) уже интегрирован с реальным backend
одногруппника — **PracticeManager.Staff.Api** (`C:\dev\opencode\teacher\PracticeManager`).

- Базовый URL backend: `http://localhost:5081`
- Префикс API: `/api/v1`
- Аутентификация: JWT (`Authorization: Bearer <token>`), роли `admin` / `teacher`
- Формат: JSON `camelCase`; перечисления — строками camelCase; даты `yyyy-MM-dd`;
  моменты времени — ISO 8601; ошибки — `application/problem+json`
- Списки: `{ "items": [...], "page": 1, "pageSize": 20, "total": 42 }`

Фронтенд обращается к backend через собственный same-origin прокси
`teacher-frontend/src/app/api/[...path]/route.ts`. Прокси:
1. принимает запросы вида `/api/v1/...`;
2. подставляет `Authorization: Bearer` из httpOnly-cookie `teacher_token`;
3. на `POST /api/v1/auth/login` сохраняет `accessToken` в cookie;
4. на `POST /api/v1/auth/logout` очищает cookie (сам backend logout не имеет).

Поэтому фронтенд не хранит токен в JS, а скачивание/предпросмотр документов работает
обычными ссылками.

---

## 1. Реальные endpoints, которые уже используются фронтендом

| Назначение | Метод и путь | Примечание |
|---|---|---|
| Вход | `POST /api/v1/auth/login` | `{ email, password }` → `{ accessToken, tokenType, expiresAt, user }` |
| Текущий пользователь | `GET /api/v1/auth/me` | `{ id, email, displayName, role, teacherId }` |
| Кабинет преподавателя | `GET /api/v1/dashboard/teacher` | `{ summary, practices, participants, pendingReviews }` |
| Ближайшие сроки | `GET /api/v1/dashboard/upcoming-deadlines` | `{ tasks, practices, generatedAt }` |
| Практики преподавателя | `GET /api/v1/practices?pageSize=100` | список ограничен `TeacherId` текущего пользователя |
| Карточка практики | `GET /api/v1/practices/{id}` | `{ practice, stages, participantCount, contracts, statusLabel, readiness }` |
| Студенты практики | `GET /api/v1/practices/{id}/participants?pageSize=100` | ФИО, группа, организация, статус, прогресс, счётчики документов |
| Карточка студента | `GET /api/v1/participants/{id}` | этапы, задание-статистика, документы, аттестация |
| Завершить этап | `PATCH /api/v1/participants/{participantId}/stages/{stageId}` | `{ "status": "completed" }` |
| Задания студента | `GET /api/v1/tasks?participantId=...` | `PracticeTask[]` |
| Все задания преподавателя | `GET /api/v1/tasks?pageSize=100` | используется как «Задания» (assignments) |
| Создать задание | `POST /api/v1/tasks` | `{ participantId, title, description?, deadline? }` |
| Комментарий к заданию | `PATCH /api/v1/tasks/{id}` | `{ teacherComment }` |
| Принять/вернуть задание | `POST /api/v1/tasks/{id}/review` | `{ decision: "accept" \| "return", comment }` |
| Документы | `GET /api/v1/documents?pageSize=100` | фильтры `participantId`, `practiceId`, `status`, `search` |
| Документы студента | `GET /api/v1/participants/{id}/documents` | |
| Карточка документа | `GET /api/v1/documents/{id}` | `{ document, versions, reviews, completeness, allowedActions, statusLabel }` |
| История версий | `GET /api/v1/documents/{id}/versions` | (также приходят в карточке документа) |
| Скачать версию | `GET /api/v1/documents/{id}/versions/{versionId}/download` | используется как `previewUrl` и `downloadUrl` |
| История проверок | `GET /api/v1/documents/{id}/reviews` | (также в карточке документа) |
| Проверка документа | `POST /api/v1/documents/{id}/review` | `{ decision: "accept" \| "return", comment }`, возврат — комментарий ≥ 5 символов |
| Аттестация | `GET /api/v1/participants/{id}/assessment` | (входит в карточку участника) |
| Сохранить аттестацию | `PUT /api/v1/participants/{id}/assessment` | `{ grade, result, comment?, assessedAt? }`; `grade` ∈ `5,4,3,2,зачтено,не зачтено`; `result` ∈ `passed, failed` |
| Справочники | `GET /api/v1/teachers/{id}`, `/groups/{id}`, `/practice-types/{id}` | используются для ФИО руководителя, группы и вида практики |

---

## 2. Недостающие endpoints (сейчас — заглушки во фронтенде)

Ниже перечислены функции, которых **нет** в Staff API, но они нужны кабинету
преподавателя. Во фронтенде они помечены `stub` и описаны здесь для будущей реализации.

### 2.1. Уведомления преподавателя

**Статус:** заглушка (`teacherData.ts`, `teacherApi.notifications`).

Сейчас backend создаёт `Notification` только для студента, а endpoint для чтения
уведомлений преподавателя отсутствует.

```
GET  /api/v1/teacher/notifications?page=1&pageSize=20&unreadOnly=false
POST /api/v1/teacher/notifications/{id}/read
POST /api/v1/teacher/notifications/read-all
```

Ответ:

```json
{
  "items": [
    {
      "id": "guid",
      "title": "Документ ожидает проверки",
      "message": "Иванов М.С. отправил отчёт по практике",
      "isRead": false,
      "link": "/teacher/documents/{documentId}",
      "createdAt": "2027-03-10T09:24:00+03:00"
    }
  ],
  "unreadCount": 1
}
```

Почему нужно: у преподавателя нет способа узнавать о новых документах, возвратах и
просроченных этапах, кроме ручного обновления списков. Сейчас фронтенд показывает
демонстрационные уведомления и не может отметить их прочитанными на сервере.

---

### 2.2. Произвольные комментарии к документу (замечания)

**Статус:** заглушка (`teacherApi.addComment`).

Backend умеет только `accept`/`return` (`ReviewDecision`), поэтому «замечание» без
смены статуса сохранить нельзя. Сейчас UI показывает форму комментария, но запрос
не уходит на сервер.

```
POST /api/v1/documents/{id}/comments
GET  /api/v1/documents/{id}/comments?page=1&pageSize=20
```

Запрос `POST`:

```json
{
  "kind": "clarification",       // clarification | return | acceptance
  "summary": "Уточните раздел «Выводы»",
  "fullText": "Уточните раздел «Выводы»: нужны количественные результаты.",
  "versionNumber": 2
}
```

Ответ — элемент истории комментариев (как `TeacherCommentDto` фронтенда):

```json
{
  "id": "guid",
  "documentId": "guid",
  "versionNumber": 2,
  "authorName": "Пузиков Д. В.",
  "authorRole": "Преподаватель",
  "kind": "clarification",
  "summary": "Уточните раздел «Выводы»",
  "fullText": "Уточните раздел «Выводы»: нужны количественные результаты.",
  "createdAt": "2027-03-10T10:00:00+03:00"
}
```

Альтернатива без новой таблицы: расширить `ReviewDecision` значением `clarification`
и не менять статус документа при таком решении. Важно вернуть `authorName`, чтобы
фронтенд не подставлял «Преподаватель» вручную.

---

### 2.3. Смена статуса задания преподавателем

**Статус:** заглушка (`teacherApi.setTaskStatus`).

Backend меняет статус задания только через `review` (`accept`/`return`). Перевести
задание в `inProgress`/`submitted` преподаватель не может. Сейчас:
- `accepted`/`returned` → реальный `POST /tasks/{id}/review`;
- остальные значения → локальная заглушка без запроса.

```
PATCH /api/v1/tasks/{id}/status
{ "status": "inProgress" }   // assigned | inProgress | submitted | accepted | returned
```

Почему нужно: на карточке студента преподаватель ведёт статус задания (назначено →
в процессе → на проверке), а не только принимает/возвращает отчёт.

---

### 2.4. Денормализованный список документов преподавателя

**Статус:** данные собираются на клиенте (`teacherApi.documents` + `loadContext`).

`GET /api/v1/documents` возвращает только `participantId`/`documentTypeId`, поэтому
фронтенд вынужден отдельно запрашивать практики и участников, чтобы показать
ФИО студента, практику, модуль и номер текущей версии. Это N+1 запросов.

Предлагается расширить ответ `GET /api/v1/documents` (или добавить
`GET /api/v1/teacher/documents`) полями:

```json
{
  "id": "guid",
  "participantId": "guid",
  "studentName": "Иванов Максим Сергеевич",
  "practiceId": "guid",
  "practiceName": "Производственная практика (по профилю специальности)",
  "moduleCode": "ПМ.02",
  "stageName": "Основной этап",
  "typeCode": "report",
  "typeName": "Отчёт по практике",
  "status": "submitted",
  "statusLabel": "На проверке",
  "currentVersionNumber": 2,
  "isRequired": true,
  "updatedAt": "2027-03-10T09:24:00+03:00",
  "teacherComment": null,
  "canAccept": true,
  "canReturn": true
}
```

Это также уберёт клиентские заглушки `printStatus = "notRequired"` и `stageName = null`.

---

### 2.5. Очередь проверки для рабочего стола

**Статус:** собирается на клиенте (`teacherApi.dashboard`).

`GET /api/v1/dashboard/teacher` отдаёт только `pendingReviews` (число). Для блока
«Документы на проверке» нужен готовый список:

```
GET /api/v1/dashboard/teacher/awaiting-reviews?limit=5
```

Ответ: массив объектов из п. 2.4 (сокращённый: `documentId`, `studentName`,
`practiceName`, `moduleCode`, `typeName`, `status`, `statusLabel`,
`currentVersionNumber`, `updatedAt`, `canAccept`, `canReturn`).

Почему нужно: сейчас фронтенд после дашборда делает дополнительные запросы
`/documents?status=submitted` + обогащение участниками.

---

### 2.6. Агрегаты прогресса преподавателя

**Статус:** считается на клиенте (`teacherApi.practices`, `teacherApi.progress`).

Нужен endpoint для страницы «Академический прогресс» и карточек практик:

```
GET /api/v1/teacher/progress?practiceId=...
```

```json
{
  "items": [
    {
      "practiceId": "guid",
      "practiceName": "Производственная практика",
      "moduleCode": "ПМ.02",
      "studentsTotal": 12,
      "studentsInProgress": 9,
      "studentsCompleted": 2,
      "studentsFailed": 1,
      "progressPercent": 64,
      "stagesTotal": 4,
      "stagesCompleted": 2,
      "documentsAwaitingReview": 3,
      "documentsAccepted": 15,
      "documentsReturned": 2,
      "averageGrade": 4.4
    }
  ]
}
```

Сейчас `stagesCompleted` и `stagesProblem` вычисляются приблизительно на клиенте,
потому что в списке практик нет этих агрегатов. `averageGrade` отсутствует вовсе.

---

### 2.7. Данные профиля преподавателя

**Статус:** частично реально (`GET /auth/me` + `GET /teachers/{id}`).

`GET /auth/me` возвращает `displayName`, `role`, `teacherId`, но не содержит
должность, специальность и группу. UI показывает `—`/пустые значения.

Предлагается расширить `GET /api/v1/auth/me`:

```json
{
  "id": "guid",
  "email": "teacher@example.com",
  "displayName": "Пузиков Дмитрий Владимирович",
  "role": "teacher",
  "teacherId": "guid",
  "position": "Руководитель практики",
  "specialtyCode": "09.02.07",
  "specialtyName": "Информационные системы",
  "group": "ИС-21"
}
```

---

### 2.8. Этапы участника: часы, сроки, просрочки

**Статус:** частично реально (`GET /participants/{id}` + `GET /practices/{id}`).

В `participant.stages` нет описания, плановых часов, сроков и признака просрочки;
эти поля берутся из `practice.stages`, а часы делятся поровну на клиенте.
`isOverdue` и `hasProblems` всегда `false`.

Предлагается расширить элементы `participant.stages`:

```json
{
  "id": "guid",
  "stageId": "guid",
  "name": "Основной этап",
  "status": "inProgress",
  "plannedStart": "2027-03-01",
  "plannedEnd": "2027-03-12",
  "plannedHours": 96,
  "completedHours": 34,
  "isOverdue": false,
  "hasProblems": true,
  "completedAt": null
}
```

---

### 2.9. Задание (assignment) как отдельная сущность

**Статус:** используется как заглушка (задания = `PracticeTask`).

В ТЗ у студента/преподавателя есть «задание практики» с описанием, требованиями,
версией шаблона и отчётом. В Staff API это `PracticeTask` без полей `requirements`,
`templateVersion`, `reportSubmittedAt`, `reportUpdatedAt`. Карточка студента
показывает «Задание не назначено».

Вариант 1 — расширить `PracticeTask` полями:

```json
{
  "requirements": "Критерии приёмки",
  "templateVersion": 1,
  "reportSubmittedAt": "2027-03-06T11:30:00+03:00",
  "reportUpdatedAt": "2027-03-06T11:30:00+03:00"
}
```

Вариант 2 — вернуть отдельный endpoint `GET /api/v1/participants/{id}/assignment`.
Сейчас фронтенд просто не показывает блок задания.

---

### 2.10. ФИО автора проверки/комментария

**Статус:** заглушка (`authorName = "Преподаватель"`).

`DocumentReview` содержит только `reviewerUserId`. Для истории проверок нужен
`reviewerName` (или `reviewer: { id, displayName, role }`). Аналогично для
`pendingReviews` и уведомлений.

---

### 2.11. Признак «печатная версия» документа

**Статус:** заглушка (`printStatus = "notRequired"`).

В документе фронтенда есть `printStatus` / `printStatusLabel`
(`notRequired | required | submitted | accepted | returned`). В backend этого нет.
Либо добавить поля в `Document`, либо убрать блок печати из UI.

---

## 3. Сводная таблица заглушек фронтенда

| Функция фронтенда | Реальный вызов | Что происходит сейчас |
|---|---|---|
| `teacherApi.notifications()` | — | демо-данные из `src/lib/teacherData.ts` |
| `teacherApi.markNotificationRead()` | — | локальный no-op |
| `teacherApi.markAllNotificationsRead()` | — | локальный no-op |
| `teacherApi.addComment()` | — | возвращает локальный `TeacherCommentDto`, документ не меняется |
| `teacherApi.setTaskStatus()` (кроме accepted/returned) | — | локальный no-op |
| `teacherApi.dashboard().awaitingReview` | `/documents?status=submitted` + клиентское обогащение | реальные данные, но N+1 |
| `teacherApi.practices().stagesCompleted/stagesProblem` | вычисляется из прогресса | приблизительно |
| `teacherApi.studentPractice().assignment` | — | всегда `null` |
| `teacherApi.document().printStatus` | — | всегда `notRequired` |
| `teacherApi.document().comments` | `/documents/{id}/reviews` | реальные проверки, автор — «Преподаватель» |

---

## 4. Рекомендуемый порядок реализации на backend

1. `GET /api/v1/teacher/notifications` + read/read-all — уведомления.
2. Денормализация `GET /api/v1/documents` (`studentName`, `practiceName`, `moduleCode`,
   `currentVersionNumber`) и `GET /api/v1/dashboard/teacher/awaiting-reviews`.
3. `POST /api/v1/documents/{id}/comments` (или `clarification` в `ReviewDecision`)
   и `reviewerName`/`authorName` в истории.
4. `PATCH /api/v1/tasks/{id}/status`.
5. `GET /api/v1/teacher/progress` и поля прогресса в списке практик.
6. Расширение `auth/me` (должность, специальность, группа) и `participant.stages`
   (часы, сроки, просрочки).
7. Поля «задания» (`requirements`, `templateVersion`, отчёты) и «печать» документа.

После появления этих endpoints заглушки в `teacher-frontend/src/lib/api.ts`
заменяются на реальные запросы без изменения UI-компонентов.
