# School Results

![CI](https://github.com/maulidiphilip/Gradebook/actions/workflows/ci.yml/badge.svg)

A full-stack school results system: teachers enter marks, the school gets class positions
and printable PDF report cards. It is designed to be used without training.

**Stack:** ASP.NET Core (.NET 11) · Entity Framework Core · PostgreSQL · Next.js 16 ·
React 19 · TypeScript · Docker · Caddy · GitHub Actions

![Admin home page](docs/screenshots/admin-home.png)

*All names and marks in the screenshots are made up.*

## Features

- **Marks:** one screen per class and subject, with unsaved changes highlighted
- **Results:** class positions (ties share a position), averages and grades, by term and year
- **Report cards:** PDF for one student or a whole class
- **Roles:** teachers are limited to their own classes and subjects
- **School year:** promote a whole class while keeping old results in the old class
- **Accounts:** password change, admin reset, account lockout
- **Any screen:** works on computers and phones
- **Operations:** automated tests, HTTPS, health check and daily database backups

## Screenshots

| Sign in | Results |
| --- | --- |
| ![Sign-in page](docs/screenshots/login.png) | ![Class results](docs/screenshots/results.png) |
| **Teacher home** | **Entering marks** |
| ![Teacher home page](docs/screenshots/teacher-home.png) | ![Mark sheet](docs/screenshots/enter-marks.png) |
| **Managing teachers** | **On a phone** |
| ![Teachers page](docs/screenshots/teachers.png) | <img src="docs/screenshots/phone.png" alt="Results on a phone" width="250"> |

## Report card

<img src="docs/screenshots/report-card.png" alt="PDF report card for a made-up student" width="500">

## Roles

| Action | Admin | Teacher |
| --- | --- | --- |
| Enter marks | any class, any term | own class and subject, current term |
| See results | overall or by subject | own subject only |
| Download report cards | yes | no |
| Add, rename, move, remove students | yes | no |
| Add, remove teachers and assign classes | yes | no |
| Promote classes | yes | no |

One class and subject has exactly one teacher per school year. The API enforces these
rules and tests cover them; hiding a button is never the only protection.

## How it fits together

    Browser ── HTTPS ──> Caddy ──> /api/*      ASP.NET Core API ──> PostgreSQL
                               └─> other pages  Next.js                 │
                                                             daily backups

| Folder | Contents |
| --- | --- |
| `Endpoints/`, `Services/` | API routes and school rules (grading, access, report cards) |
| `Models/`, `Data/`, `Migrations/` | Database tables and their history |
| `web/` | Next.js screens |
| `tests/` | Unit and integration tests |
| `deploy/` | Web server and backup scripts |

## Run it

### Try it with Docker

Needs Docker. Create `.env.prod` in the project folder (never commit it). Use your own
values; letters, numbers and hyphens only, and an admin password of at least 10
characters with upper case, lower case, a number and a hyphen:

    DOMAIN=localhost
    POSTGRES_PASSWORD=choose-a-long-random-value
    ADMIN_EMAIL=admin@school.test
    ADMIN_PASSWORD=Choose-Your-Own-1

Then:

    git clone https://github.com/maulidiphilip/Gradebook.git
    cd Gradebook
    # put .env.prod here
    docker compose -f compose.prod.yaml --env-file .env.prod up -d --build

Open https://localhost. The browser warns about the local certificate; that is expected.

### Develop

Needs the .NET 11 SDK, Node.js 24 and Docker. Put `POSTGRES_PASSWORD=...` in `.env`, then
replace the capitalised placeholders:

    docker compose up -d
    dotnet user-secrets set "ConnectionStrings:School" "Host=localhost;Database=school_results;Username=postgres;Password=DB_PASSWORD"
    dotnet user-secrets set "Admin:Email" "admin@school.test"
    dotnet user-secrets set "Admin:Password" "YOUR_ADMIN_PASSWORD"
    dotnet run

In a second terminal:

    cd web
    npm install
    npm run dev

Open http://localhost:3000. A new development database starts with a few made-up students.

### Settings

- School name, year and term: `School` in `appsettings.json`
- Grade boundaries: `Services/Grading.cs`

Rebuild the app after changing either one.

## Test (Git Bash)

With the development database running:

    export TEST_DB="Host=localhost;Username=postgres;Password=$(grep '^POSTGRES_PASSWORD=' .env | cut -d= -f2- | tr -d '\r')"
    dotnet test tests/SchoolResults.Tests

## API

Behind Caddy every path starts with `/api`. Add `?year=2026/27&term=2` to choose a term.

| Method and path | Who |
| --- | --- |
| POST `/auth/login` | anyone |
| POST `/auth/logout`, `/auth/change-password`; GET `/auth/me`, `/marksheets` | signed in |
| GET `/students`; PUT `/students/{id}/marks/{subject}` | admin, teacher |
| GET `/classes/{class}/marks/{subject}`, `/classes/{class}/results` | admin, teacher |
| POST `/students`; PUT, DELETE `/students/{id}`; PUT `/students/{id}/enrolment` | admin |
| GET, POST `/teachers`; DELETE `/teachers/{id}`; POST `/teachers/{id}/reset-password` | admin |
| POST `/teachers/{id}/assignments`; DELETE `/teachers/{id}/assignments/{assignmentId}` | admin |
| POST `/classes/{class}/promote` | admin |
| GET `/students/{id}/report-card`, `/classes/{class}/report-cards` | admin |
| GET `/health` | anyone |

## Operations

**Deploy on a server:** use the Docker steps above with `DOMAIN` set to your domain, ports
80 and 443 open, and new passwords.

**Backups** are saved daily to `backups/` and kept for 14 days. Copy them to another
machine too. To restore (this replaces the current data):

    docker compose -f compose.prod.yaml --env-file .env.prod stop app
    docker compose -f compose.prod.yaml --env-file .env.prod exec backup sh /deploy/restore.sh FILE.dump
    docker compose -f compose.prod.yaml --env-file .env.prod start app

**Forgotten admin password:**

    docker compose -f compose.prod.yaml --env-file .env.prod run --rm -e NEW_PASSWORD='New-Password-1' app reset-password you@example.org

## Security

See [docs/SECURITY.md](docs/SECURITY.md) for the protections and the known limits.

## Roadmap

- Separate midterm and end-of-term scores, with weights
- A record of who changed which mark
- Two-factor sign-in

## Credits

PDF report cards use [QuestPDF](https://www.questpdf.com), which has its own licence terms.
