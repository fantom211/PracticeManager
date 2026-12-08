# Docker

## Staff API и кабинет учебной части

Запуск из каталога `asp`, рядом с `PracticeManager.Staff.sln`:

```powershell
Copy-Item .env.example .env
```

В `.env` задайте `POSTGRES_PASSWORD` и случайный `JWT_KEY` длиной не менее 32 символов.
Пример генерации секретов в PowerShell:

```powershell
$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
[Convert]::ToBase64String($bytes)
$rng.Dispose()
```

Используйте разные значения для пароля БД и JWT. Не добавляйте `.env` в Git.

```powershell
docker compose config --quiet
docker compose up -d --build
docker compose ps
docker compose logs -f staff-api frontend
```

- Кабинет: `http://localhost:3100/staff/login`.
- Staff API: `http://localhost:5081/swagger`.
- Готовность API: `http://localhost:5081/ready`.
- База доступна только внутри сети Compose, порт PostgreSQL на хост не публикуется.

Порты меняются через `FRONTEND_PORT` и `STAFF_PORT`. Если локальные серверы уже занимают
3100/5081, задайте другие порты в `.env` или остановите соответствующие локальные процессы.
Путь сборки фронтенда задаётся `FRONTEND_CONTEXT`; значение по умолчанию соответствует
текущему расположению `../front/PracticeManager/frontend` относительно каталога `asp`.

Контейнеры используют собственную БД, не локальную PostgreSQL Windows. При первом запуске
Staff применяет миграции (`Database__MigrateOnStartup=true`) и существующий демосидер.
Доступны демопользователи `admin@example.com / Admin123!` и преподаватели из README.
Созданный ранее локально `uchebka@example.com` в новую Docker-БД автоматически не переносится.
Этот набор предназначен для разработки: не публикуйте его с демопаролями в интернете.
Автомиграции рассчитаны на один экземпляр API; при масштабировании выполняйте их отдельным
контролируемым этапом развёртывания, до запуска реплик.

Volumes сохраняют БД, загруженные файлы и логи. `docker compose down` сохраняет данные.
`docker compose down -v` удаляет volumes и все данные, используйте только для намеренного сброса.
Обновление: `docker compose up -d --build`. Перед миграциями существующей БД делайте резервную копию.

Для студенческого раздела необходим отдельный Student API. `STUDENT_API_URL` по умолчанию
указывает на `http://host.docker.internal:5080` (Docker Desktop). Для кабинета `/staff`
Student API не требуется. Студенческий URL в Next.js задаётся во время сборки образа:
при его изменении пересоберите frontend. `STAFF_BACKEND_URL` читается серверным proxy
во время выполнения и в Compose указывает на `http://staff-api:8080`.

## Весь проект со Student API

В `front/PracticeManager/docker-compose.yml` сохранены Student API и его БД, добавлены
`staff-api` и `staff-db`. Из каталога `front/PracticeManager`:

```powershell
Copy-Item .env.example .env
# Заполните STAFF_POSTGRES_PASSWORD и STAFF_JWT_KEY.
docker compose config --quiet
docker compose up -d --build
```

Общий frontend: `http://localhost:3000/staff/login`; студенческий раздел остаётся по
старым адресам. Используйте один вариант Compose, а не оба одновременно на одинаковых портах.
Раздельные БД сохраняются; их UUID и обмен нужно настраивать отдельно, Docker не выполняет
сопоставление данных автоматически. Секреты событий задаются через `STUDENT_EVENT_TOKEN`
и `STUDENT_FILE_TOKEN`, при этом отправитель Student API должен быть настроен согласованно.

## Только frontend

В `front/PracticeManager/frontend` добавлен отдельный `docker-compose.yml` для запуска
интерфейса с уже работающими API на хосте:

```powershell
docker compose up -d --build
```

По умолчанию: frontend 3100, Staff API на хосте 5081, Student API 5080.
Переменные описаны в `frontend/.env.example`. `.env` Next.js для запуска без Docker
не должен содержать адрес `host.docker.internal`: используйте `http://127.0.0.1:5081`.

## Сборка отдельных образов

```powershell
# Из asp:
docker build -t practice-staff-api .
# Из front/PracticeManager/frontend:
docker build --build-arg BACKEND_URL=http://backend:8080 -t practice-frontend .
```

Backend: многоэтапная сборка .NET 8, запуск не от root, порт 8080, healthcheck `/ready`.
Frontend: многоэтапная сборка Node.js 22, Next.js standalone, запуск от `node`, порт 3000.
`.dockerignore` исключают секреты окружения, локальные сборки, зависимости, логи и данные.
