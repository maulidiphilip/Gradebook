using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;

namespace SchoolResults.Services;

// Answers one question: "is this user allowed to do that?"
public class TeacherAccess(SchoolContext db)
{
    // The classes a teacher teaches (any subject)
    public async Task<List<string>> ClassesAsync(ClaimsPrincipal user)
    {
        var teacherId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        return await db.Assignments
            .Where(a => a.TeacherId == teacherId)
            .Select(a => a.ClassName)
            .Distinct()
            .ToListAsync();
    }

    public async Task<bool> CanViewClassAsync(ClaimsPrincipal user, string className) =>
        user.IsInRole(Roles.Admin) ||
        (await ClassesAsync(user)).Contains(className.ToUpperInvariant());

    // Teachers need an assignment for BOTH the student's class and the subject
    public async Task<bool> CanEnterMarkAsync(ClaimsPrincipal user, int studentId, string subject)
    {
        if (user.IsInRole(Roles.Admin)) return true;

        var teacherId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var wanted = subject.ToLower();

        return await db.Students
            .Where(s => s.Id == studentId)
            .AnyAsync(s => db.Assignments.Any(a =>
                a.TeacherId == teacherId &&
                a.ClassName == s.ClassName &&
                a.Subject.ToLower() == wanted));
    }
}
