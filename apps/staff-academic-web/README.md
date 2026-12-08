# PracticeManager Frontend

Next.js frontend with a student cabinet and an academic office cabinet.
The academic office uses the real ASP.NET Staff API with role `admin`.
Student pages use the separate Student API. No mock writes are used.

## Local development

Requires Node.js 22 or later.

```powershell
npm ci
$env:STAFF_BACKEND_URL='http://127.0.0.1:5081'
$env:BACKEND_URL='http://127.0.0.1:5080'
npm run dev -- --port 3100
```

Academic office: `http://localhost:3100/staff/login`.
Student cabinet: `http://localhost:3100/practice`.
Use an existing Staff account with role `admin`; accounts are stored in the backend,
not in this repository. The local demo backend seeds `admin@example.com / Admin123!`.
Do not use demo credentials on a public deployment.

Staff backend: https://github.com/redmeet288/PracticeManager

## Docker

```powershell
docker compose up -d --build
```

This Compose runs only the frontend. It connects to Staff API on host port 5081
and Student API on host port 5080 using Docker Desktop `host.docker.internal`.
See `.env.example` for configurable ports and URLs.
The Student URL is baked into Next.js rewrites during build; rebuild the image
after changing it. The Staff URL is read by the server proxy at runtime.
Use localhost URLs for local npm development, not Docker hostnames.

## Checks

```powershell
npm run lint
npx tsc --noEmit
npm run build
$env:STAFF_UI_EMAIL='<admin email>'
$env:STAFF_UI_PASSWORD='<password>'
node scripts/test-academic.mjs
```

The browser test uses installed Google Chrome and a running frontend/backend.
It creates and deletes its own test organization. Run on a development database.
Tokens are kept in an httpOnly cookie; secrets, dependencies, builds and screenshots
are excluded from Git. Details and current limitations: `docs/academic-office.md`.

The student frontend originated from https://github.com/fantom211/PracticeManager.
This repository contains the extracted frontend with the academic office additions.
