using System.Security.Claims;
using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// Connects URLs to code. Everything here needs a logged-in user.
public static class StudentEndpoints
{
    public static void MapStudentEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("").RequireAuthorization();

        // Admins see every student, teachers only their own classes
        api.MapGet("/students", async (ClaimsPrincipal user, StudentStore store, TeacherAccess access) =>
        {
            var students = await store.GetAllAsync();
            if (user.IsInRole(Roles.Admin)) return students;

            var classes = await access.ClassesAsync(user);
            // Names and classes only: marks are hidden from this list
            return students
                .Where(s => classes.Contains(s.ClassName))
                .Select(s => s with { Marks = new() })
                .ToList();
        });

        // Add a student (admin only)
        api.MapPost("/students", async (NewStudent input, StudentStore store) =>
        {
            var name = input.Name?.Trim();
            var className = input.ClassName?.Trim().ToUpperInvariant();

            // Never trust input. The length limits match the database.
            if (string.IsNullOrEmpty(name) || name.Length > 100)
                return Results.BadRequest(new { error = "name is required (max 100 characters)" });

            if (string.IsNullOrEmpty(className) || className.Length > 10)
                return Results.BadRequest(new { error = "className is required (max 10 characters)" });

            var student = await store.AddAsync(name, className);
            return Results.Created($"/students/{student.Id}", student);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // Add or correct one mark
        api.MapPut("/students/{id:int}/marks/{subject}", async (
            int id, string subject, NewMark input,
            ClaimsPrincipal user, StudentStore store, TeacherAccess access) =>
        {
            subject = subject.Trim();

            if (subject.Length is 0 or > 50)
                return Results.BadRequest(new { error = "subject is required (max 50 characters)" });

            if (input.Score is not (>= 0 and <= 100))
                return Results.BadRequest(new { error = "score must be from 0 to 100" });

            // Check permission BEFORE changing anything (403 Forbidden)
            if (!await access.CanEnterMarkAsync(user, id, subject))
                return Results.Forbid();

            var student = await store.SetMarkAsync(id, subject, input.Score.Value);
            if (student is null) return Results.NotFound();

            // A teacher gets back only the mark they entered, not other subjects
            return user.IsInRole(Roles.Admin)
                ? Results.Ok(student)
                : Results.NoContent();
        });

        // Ranked results for one class
        api.MapGet("/classes/{className}/results", async (
            string className, ClaimsPrincipal user, StudentStore store, TeacherAccess access) =>
        {
            if (!await access.CanViewClassAsync(user, className))
                return Results.Forbid();

            return Results.Ok(await store.GetResultsAsync(className));
        });
    }
}
