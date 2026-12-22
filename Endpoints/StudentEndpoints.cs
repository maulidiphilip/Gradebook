using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// Connects URLs to code.
public static class StudentEndpoints
{
    public static void MapStudentEndpoints(this WebApplication app)
    {
        // List every student
        app.MapGet("/students", (StudentStore store) => store.GetAll());

        // Add a student
        app.MapPost("/students", (NewStudent input, StudentStore store) =>
        {
            // Never trust input: reject blank values (400 Bad Request).
            if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.ClassName))
                return Results.BadRequest(new { error = "name and className are required" });

            var student = store.Add(input.Name.Trim(), input.ClassName.Trim().ToUpperInvariant());

            // 201 Created
            return Results.Created($"/students/{student.Id}", student);
        });

        // Add or correct one mark
        app.MapPut("/students/{id:int}/marks/{subject}",
            (int id, string subject, NewMark input, StudentStore store) =>
        {
            if (string.IsNullOrWhiteSpace(subject))
                return Results.BadRequest(new { error = "subject is required" });

            // "is not (>= 0 and <= 100)" also catches a missing (null) score.
            if (input.Score is not (>= 0 and <= 100))
                return Results.BadRequest(new { error = "score must be from 0 to 100" });

            var student = store.SetMark(id, subject.Trim(), input.Score.Value);

            return student is null ? Results.NotFound() : Results.Ok(student);
        });

        // Ranked results for one class
        app.MapGet("/classes/{className}/results",
            (string className, StudentStore store) => store.GetResults(className));
    }
}
