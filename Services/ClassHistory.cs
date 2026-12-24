using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;

namespace SchoolResults.Services;

// Moves students between classes without losing where they were before.
public class ClassHistory(SchoolContext db)
{
    // Puts one student in a class for one year. False if no such student.
    public async Task<bool> EnrolAsync(int studentId, string year, string className)
    {
        var student = await db.Students
            .Include(s => s.Enrolments)
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student is null) return false;

        Set(student, year, className);
        await db.SaveChangesAsync();
        return true;
    }

    // Moves a whole class into a new year. Students who already have a class
    // for that year are skipped, so running it twice is safe.
    public async Task<int> PromoteAsync(string fromClass, string fromYear, string toYear, string toClass)
    {
        var students = await db.Students
            .Include(s => s.Enrolments)
            .Where(s => s.Enrolments.Any(e => e.Year == fromYear && e.ClassName == fromClass))
            .ToListAsync();

        var moving = students.Where(s => s.Enrolments.All(e => e.Year != toYear)).ToList();

        foreach (var student in moving) Set(student, toYear, toClass);

        await db.SaveChangesAsync(); // all saved together, or none
        return moving.Count;
    }

    // Gives students created before class history an enrolment for this year
    public async Task BackfillAsync(string year)
    {
        var missing = await db.Students
            .Where(s => !s.Enrolments.Any())
            .ToListAsync();

        foreach (var student in missing)
            student.Enrolments.Add(new Enrolment { Year = year, ClassName = student.ClassName });

        await db.SaveChangesAsync();
    }

    private static void Set(Student student, string year, string className)
    {
        var enrolment = student.Enrolments.FirstOrDefault(e => e.Year == year);

        if (enrolment is null)
            student.Enrolments.Add(new Enrolment { Year = year, ClassName = className });
        else
            enrolment.ClassName = className;

        // ClassName on the student always shows the newest year's class
        student.ClassName = student.Enrolments.OrderByDescending(e => e.Year).First().ClassName;
    }
}
