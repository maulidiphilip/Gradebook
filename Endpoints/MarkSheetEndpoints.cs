using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// What the mark entry screen needs, for the current term.
public static class MarkSheetEndpoints
{
    public static void MapMarkSheetEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("").RequireAuthorization();

        // Which sheets can I open?
        api.MapGet("/marksheets", async (ClaimsPrincipal user, SchoolContext db, TermCalendar calendar) =>
        {
            var period = calendar.Current;
            var isAdmin = user.IsInRole(Roles.Admin);
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            // Admins may open any class
            var classes = isAdmin
                ? await db.Enrolments
                    .Where(e => e.Year == period.Year)
                    .Select(e => e.ClassName)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync()
                : new List<string>();

            // Teachers open only what they are assigned
            var sheets = await db.Assignments
                .Where(a => a.TeacherId == userId && a.Year == period.Year)
                .OrderBy(a => a.ClassName).ThenBy(a => a.Subject)
                .Select(a => new { a.ClassName, a.Subject })
                .ToListAsync();

            return new { period.Year, period.Term, isAdmin, classes, sheets };
        });

        // The students of a class with their score in ONE subject
        api.MapGet("/classes/{className}/marks/{subject}", async (
            string className, string subject, ClaimsPrincipal user,
            SchoolContext db, TermCalendar calendar) =>
        {
            var period = calendar.Current;
            var wantedClass = className.ToUpperInvariant();
            var wanted = subject.Trim().ToLower();
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!user.IsInRole(Roles.Admin) && !await db.Assignments.AnyAsync(a =>
                    a.TeacherId == userId && a.Year == period.Year &&
                    a.ClassName == wantedClass && a.Subject.ToLower() == wanted))
                return Results.Forbid();

            var rows = await db.Students
                .AsNoTracking()
                .Where(s => s.Enrolments.Any(e => e.Year == period.Year && e.ClassName == wantedClass))
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    StudentId = s.Id,
                    s.Name,
                    Score = s.Marks
                        .Where(m => m.Year == period.Year && m.Term == period.Term &&
                                    m.Subject.ToLower() == wanted)
                        .Select(m => (int?)m.Score) // null = no mark yet
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Results.Ok(rows);
        });
    }
}
