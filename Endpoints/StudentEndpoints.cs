using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// Connects URLs to code.
public static class StudentEndpoints
{
    public static void MapStudentEndpoints(this WebApplication app)
    {
        // List every student
        app.MapGet("/students", (StudentStore store) => store.GetAllAsync());

        // Add a student
        app.MapPost("/students", async (NewStudent input, StudentStore store) =>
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
        });

        // Add or correct one mark
        app.MapPut("/students/{id:int}/marks/{subject}",
            async (int id, string subject, NewMark input, StudentStore store) =>
        {
            subject = subject.Trim();

            if (subject.Length is 0 or > 50)
                return Results.BadRequest(new { error = "subject is required (max 50 characters)" });

            if (input.Score is not (>= 0 and <= 100))
                return Results.BadRequest(new { error = "score must be from 0 to 100" });

            var student = await store.SetMarkAsync(id, subject, input.Score.Value);
            return student is null ? Results.NotFound() : Results.Ok(student);
        });

        // Ranked results for one class
        app.MapGet("/classes/{className}/results",
            (string className, StudentStore store) => store.GetResultsAsync(className));
    }
}
