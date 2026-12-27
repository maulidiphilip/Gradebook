using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// Connects URLs to code. Everything here needs a logged-in user.
// Add ?year=2026/27&term=2 to a URL to choose a term (default: current).
public static class StudentEndpoints
{
    public static void MapStudentEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("").RequireAuthorization();

        // Admins see every student, teachers only their own classes
        api.MapGet("/students", async (
            string? year, int? term, ClaimsPrincipal user,
            StudentStore store, TeacherAccess access, TermCalendar calendar) =>
        {
            if (calendar.Resolve(year, term) is not { } period) return BadTerm();

            var students = await store.GetAllAsync(period);
            if (user.IsInRole(Roles.Admin)) return Results.Ok(students);

            var classes = await access.ClassesAsync(user, period.Year);
            // Names and classes only: marks are hidden from this list
            return Results.Ok(students
                .Where(s => classes.Contains(s.ClassName))
                .Select(s => s with { Marks = new() }));
        });

        // Add a student (admin only)
        api.MapPost("/students", async (NewStudent input, StudentStore store, TermCalendar calendar) =>
        {
            var name = input.Name?.Trim();
            var className = input.ClassName?.Trim().ToUpperInvariant();

            // Never trust input. The length limits match the database.
            if (string.IsNullOrEmpty(name) || name.Length > 100)
                return Results.BadRequest(new { error = "name is required (max 100 characters)" });

            if (string.IsNullOrEmpty(className) || className.Length > 10)
                return Results.BadRequest(new { error = "className is required (max 10 characters)" });

            var student = await store.AddAsync(name, className, calendar.Current.Year);
            return Results.Created($"/students/{student.Id}", student);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // Correct a misspelled name (admin only)
        api.MapPut("/students/{id:int}", async (int id, StudentName input, SchoolContext db) =>
        {
            var name = input.Name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 100)
                return Results.BadRequest(new { error = "name is required (max 100 characters)" });

            var changed = await db.Students.Where(s => s.Id == id)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.Name, name));

            return changed == 0 ? Results.NotFound() : Results.NoContent();
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // Remove a student AND all their marks and history (admin only)
        api.MapDelete("/students/{id:int}", async (int id, SchoolContext db) =>
        {
            var deleted = await db.Students.Where(s => s.Id == id).ExecuteDeleteAsync();
            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // Add or correct one mark
        api.MapPut("/students/{id:int}/marks/{subject}", async (
            int id, string subject, NewMark input,
            string? year, int? term, ClaimsPrincipal user,
            StudentStore store, TeacherAccess access, TermCalendar calendar) =>
        {
            if (calendar.Resolve(year, term) is not { } period) return BadTerm();

            // Teachers may only change the current term. Admins may fix any term.
            if (!user.IsInRole(Roles.Admin) && period != calendar.Current)
                return Results.Forbid();

            subject = subject.Trim();

            if (subject.Length is 0 or > 50)
                return Results.BadRequest(new { error = "subject is required (max 50 characters)" });

            if (input.Score is not (>= 0 and <= 100))
                return Results.BadRequest(new { error = "score must be from 0 to 100" });

            // Check permission BEFORE changing anything (403 Forbidden)
            if (!await access.CanEnterMarkAsync(user, id, subject, period.Year))
                return Results.Forbid();

            var student = await store.SetMarkAsync(id, subject, input.Score.Value, period);
            if (student is null) return Results.NotFound();

            // A teacher gets back only the mark they entered, not other subjects
            return user.IsInRole(Roles.Admin)
                ? Results.Ok(student)
                : Results.NoContent();
        });

        // Set or change one student's class for a year (admin only)
        api.MapPut("/students/{id:int}/enrolment", async (
            int id, NewEnrolment input, ClassHistory history, TermCalendar calendar) =>
        {
            var className = input.ClassName?.Trim().ToUpperInvariant();

            if (calendar.Resolve(input.Year, 1) is not { } period ||
                string.IsNullOrEmpty(className) || className.Length > 10)
                return Results.BadRequest(new { error = "year and className are required" });

            return await history.EnrolAsync(id, period.Year, className)
                ? Results.NoContent()
                : Results.NotFound();
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // Move a whole class up at the end of the year (admin only)
        api.MapPost("/classes/{className}/promote", async (
            string className, Promotion input, ClassHistory history, TermCalendar calendar) =>
        {
            var toClass = input.ToClass?.Trim().ToUpperInvariant();

            if (string.IsNullOrEmpty(input.FromYear) || string.IsNullOrEmpty(input.ToYear) ||
                calendar.Resolve(input.FromYear, 1) is null || calendar.Resolve(input.ToYear, 1) is null ||
                string.CompareOrdinal(input.ToYear, input.FromYear) <= 0 ||
                string.IsNullOrEmpty(toClass) || toClass.Length > 10)
                return Results.BadRequest(new { error = "fromYear, a later toYear and toClass are required" });

            var moved = await history.PromoteAsync(
                className.ToUpperInvariant(), input.FromYear, input.ToYear, toClass);

            return Results.Ok(new { moved });
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // Ranked results for one class.
        // Admins see overall results, or one subject. Teachers MUST name a subject
        // they teach to that class, and see that subject only.
        api.MapGet("/classes/{className}/results", async (
            string className, string? subject, string? year, int? term, ClaimsPrincipal user,
            StudentStore store, TeacherAccess access, TermCalendar calendar) =>
        {
            if (calendar.Resolve(year, term) is not { } period) return BadTerm();

            subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim();

            if (!user.IsInRole(Roles.Admin) &&
                (subject is null || !await access.TeachesAsync(user, className, subject, period.Year)))
                return Results.Forbid();

            return Results.Ok(await store.GetResultsAsync(className, period, subject));
        });
    }

    private static IResult BadTerm() =>
        Results.BadRequest(new { error = "year must look like 2026/27 and term must be 1 to 3" });
}
