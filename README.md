# PracticeManager

Монорепозиторий с раздельными сервисами (без вложенности фронтов/бэкендов друг в друга).

## Структура

- `apps/student-api/` - backend студента (ASP.NET Core, PostgreSQL, EF Core)
- `apps/student-web/` - единый frontend-портал (студент + `/staff/*` для преподавателя/учебной части)
- `apps/staff-api/` - backend преподавателя/учебной части (PracticeManager.Staff.Api)
- `apps/staff-teacher-web/` - отдельный frontend преподавателя (опционально, legacy/profile)
- `apps/staff-academic-web/` - отдельный frontend учебной части (опционально, profile)
- `templates/` - DOCX шаблоны
- `docs/` - ТЗ/документация

## Docker Compose (основной запуск)

Один compose-файл поднимает весь стек:

```bash
docker compose up --build -d
```

Сервисы по умолчанию:
- `portal-web` (единый frontend): http://localhost:3000 (студент) и http://localhost:3000/staff/login (преподаватель/учебная часть)
- `student-api`: http://localhost:5080
- `staff-api`: http://localhost:5081
- `student-db`, `staff-db` - отдельные PostgreSQL контейнеры (у каждого backend своя схема/миграции)

Демо-вход staff (в режиме mock): `teacher@example.com / Teacher123!`, `admin@example.com / Admin123!`

## Режим staff фронтенда

`portal-web` поддерживает:
- `STAFF_FRONTEND_API_MODE=mock` (по умолчанию) - встроенные демо-данные/заглушки для staff-функций
- `STAFF_FRONTEND_API_MODE=http` - проксирование в `staff-api` (`STAFF_BACKEND_URL`)

## Опционально: раздельные staff frontend'ы

Если нужны старые/отдельные web-приложения преподавателя и учебной части:

```bash
docker compose --profile staff-split-web up --build -d
```

Доп. адреса:
- teacher web: http://localhost:3001
- academic web: http://localhost:3100

## Полезные команды

```bash
docker compose config
docker compose ps
docker compose logs -f portal-web
docker compose logs -f student-api
docker compose logs -f staff-api
docker compose down
```
