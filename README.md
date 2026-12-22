# School Results

A school results and report card system built with ASP.NET Core.

## Current features
- Add students and enter marks (0 to 100)
- Averages, grades and class positions, with shared positions for ties
- Students with no marks are listed without a position
- Data saved in PostgreSQL

There is **no login yet**, so do not deploy it or enter real student data.

## Setup
Needs the .NET 11 SDK and PostgreSQL.

    dotnet tool install --global dotnet-ef --version 11.0.0
    dotnet restore
    dotnet user-secrets set "ConnectionStrings:School" "Host=localhost;Database=school_results;Username=postgres;Password=YOUR_PASSWORD"

If the repository has no `Migrations` folder yet, create it:

    dotnet ef migrations add InitialCreate

## Run

    dotnet run

The database and tables are created on first run in development.
Then open http://localhost:5080/classes/2A/results
or use the requests in `requests.http`.
