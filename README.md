# School Results

A school results and report card system built with ASP.NET Core.

## Current features
- Add students and enter marks (0 to 100)
- Averages, grades and class positions, with shared positions for ties
- Data saved in PostgreSQL
- Login with Admin and Teacher roles
- Teachers enter marks only for their assigned classes and subjects
- PDF report cards for one student or a whole class (admin only)
- Marks, results and report cards per term (teachers edit the current term only)

Set the current term in `appsettings.json` as `School:Year` ("2026/27") and `School:Term` (1 to 3).

PDFs are made with [QuestPDF](https://www.questpdf.com), which has its own licence terms.

This is still in development. Do not enter real student data.

## Setup
Needs the .NET 11 SDK and Docker.

Create a `.env` file (it is not committed):

    POSTGRES_PASSWORD=choose-one
    ADMIN_PASSWORD=Choose-Another-1
    TEACHER_PASSWORD=Choose-Another-2

Account passwords need 10+ characters with upper case, lower case, a number and a symbol.

Then, using your own passwords:

    docker compose up -d
    dotnet tool install --global dotnet-ef --version 11.0.0
    dotnet user-secrets set "ConnectionStrings:School" "Host=localhost;Database=school_results;Username=postgres;Password=DB_PASSWORD"
    dotnet user-secrets set "Admin:Email" "admin@school.test"
    dotnet user-secrets set "Admin:Password" "YOUR_ADMIN_PASSWORD"
    dotnet run

Test with `requests.http` (VS Code REST Client extension).
