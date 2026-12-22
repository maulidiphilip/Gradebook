# School Results

A school results and report card system built with ASP.NET Core.

## Current features
- Add students and enter marks (0 to 100)
- Averages, grades and class positions, with shared positions for ties
- Students with no marks are listed without a position

Data is kept in memory and resets on restart. There is **no login yet**,
so do not deploy it or enter real student data.

## Run
Needs the .NET 11 SDK.

    dotnet run

Then open http://localhost:5080/classes/2A/results
or use the requests in `requests.http`.
