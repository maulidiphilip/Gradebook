using Microsoft.EntityFrameworkCore;
using SchoolResults.Models;

namespace SchoolResults.Data;

// MADE-UP students for development. Never put real records in a public repo.
public static class SampleData
{
    public static async Task AddIfEmptyAsync(SchoolContext db)
    {
        if (await db.Students.AnyAsync()) return; // already has data

        // Saved one at a time so the ids are 1, 2, 3, 4 in this order
        await AddAsync(db, "Student One", ("Maths", 72), ("English", 65), ("ICT", 88));
        await AddAsync(db, "Student Two", ("Maths", 75), ("English", 75), ("ICT", 75));
        await AddAsync(db, "Student Three", ("Maths", 55), ("English", 68), ("ICT", 60));
        await AddAsync(db, "Student Four"); // no marks yet
    }

    private static async Task AddAsync(SchoolContext db, string name, params (string Subject, int Score)[] marks)
    {
        var student = new Student { Name = name, ClassName = "2A" };

        foreach (var (subject, score) in marks)
            student.Marks.Add(new Mark { Subject = subject, Score = score, Year = "2026/27", Term = 1 });

        db.Students.Add(student);
        await db.SaveChangesAsync(); // this is when the SQL INSERT runs
    }
}
