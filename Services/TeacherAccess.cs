using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;

namespace SchoolResults.Services;

// Answers one question: "is this user allowed to do that?"
public class TeacherAccess(SchoolContext db)
{
    public async Task<List<string>> ClassesAsync(ClaimsPrincipal user, string year)
    {
        var teacherId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        return await db.Assignments
            .Where(a => a.TeacherId == teacherId && a.Year == year)
            .Select(a => a.ClassName)
            .Distinct()
            .ToListAsync();
    }

    public async Task<bool> CanViewClassAsync(ClaimsPrincipal user, string className, string year) =>
        user.IsInRole(Roles.Admin) ||
        (await ClassesAsync(user, year)).Contains(className.ToUpperInvariant());

    // Teachers need an assignment for the student's class AND subject that year
    public async Task<bool> CanEnterMarkAsync(ClaimsPrincipal user, int studentId, string subject, string year)
    {
        if (user.IsInRole(Roles.Admin)) return true;

        var teacherId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var wanted = subject.ToLower();

        return await db.Enrolments
            .Where(e => e.StudentId == studentId && e.Year == year)
            .AnyAsync(e => db.Assignments.Any(a =>
                a.TeacherId == teacherId && a.Year == year &&
                a.ClassName == e.ClassName && a.Subject.ToLower() == wanted));
    }
}
