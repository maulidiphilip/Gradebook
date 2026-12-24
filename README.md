# School Results

A school results and report card back end built with ASP.NET Core and PostgreSQL.

## Features
- Students, marks, grades and class positions (with ties), per term and year
- Class history and end-of-year promotion
- Admin and Teacher roles; teachers edit only their own classes and subjects
- Password change, admin reset, account lockout
- PDF report cards ([QuestPDF](https://www.questpdf.com), which has its own licence)
- Automated tests, and deployment with HTTPS and daily backups

## API
| Method and URL | Who |
|---|---|
| POST `/auth/login`, `/auth/logout`, `/auth/change-password`; GET `/auth/me` | users |
| GET/POST `/teachers`; POST `/teachers/{id}/reset-password` | admin |
| POST/DELETE `/teachers/{id}/assignments` | admin |
| GET `/students`; PUT `/students/{id}/marks/{subject}` | admin, teacher |
| POST `/students`; PUT `/students/{id}/enrolment` | admin |
| POST `/classes/{class}/promote` | admin |
| GET `/classes/{class}/results` | admin, teacher |
| GET `/students/{id}/report-card`, `/classes/{class}/report-cards` | admin |

Add `?year=2026/27&term=2` to choose a term.

## Develop
Needs the .NET 11 SDK and Docker. Put `POSTGRES_PASSWORD=...` in `.env`, then:

    docker compose up -d
    dotnet user-secrets set "ConnectionStrings:School" "Host=localhost;Database=school_results;Username=postgres;Password=DB_PASSWORD"
    dotnet user-secrets set "Admin:Email" "admin@school.test"
    dotnet user-secrets set "Admin:Password" "YOUR_ADMIN_PASSWORD"
    dotnet run

Set the current `School:Year` and `School:Term` in `appsettings.json`.

## Test (Git Bash)

    export TEST_DB='Host=localhost;Username=postgres;Password=DB_PASSWORD'
    dotnet test tests/SchoolResults.Tests

## Deploy
On a server with Docker, with your domain pointing to it and ports 80 and 443 open,
create `.env.prod` (never commit it; letters, numbers and hyphens only):

    DOMAIN=results.example.org
    POSTGRES_PASSWORD=long-random-value
    ADMIN_EMAIL=you@example.org
    ADMIN_PASSWORD=Long-Random-Value-1

    docker compose -f compose.prod.yaml --env-file .env.prod up -d --build

## Backups
Saved daily to `backups/`. **Copy them to another machine too.** Restore with:

    docker compose -f compose.prod.yaml --env-file .env.prod stop app
    docker compose -f compose.prod.yaml --env-file .env.prod exec backup sh /deploy/restore.sh FILE.dump
    docker compose -f compose.prod.yaml --env-file .env.prod start app

## Forgotten admin password

    docker compose -f compose.prod.yaml --env-file .env.prod run --rm -e NEW_PASSWORD='New-Password-1' app reset-password you@example.org
