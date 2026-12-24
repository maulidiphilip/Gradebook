using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;

namespace SchoolResults.Services;

// Reads and writes students in the database.
// "async/await" works like in JavaScript: the server can handle other
// requests while it waits for the database.
public class StudentStore(SchoolContext db)
{
    public async Task<List<StudentView>> GetAllAsync(Period period)
    {
        var students = await db.Students
            .AsNoTracking()              // read only, so it is faster
            // load only this term's marks
            .Include(s => s.Marks.Where(m => m.Year == period.Year && m.Term == period.Term))
            .OrderBy(s => s.Id)
            .ToListAsync();

        return students.Select(ToView).ToList();
    }

    public async Task<StudentView> AddAsync(string name, string className)
    {
        var student = new Student { Name = name, ClassName = className };

        db.Students.Add(student);
        await db.SaveChangesAsync();

        return ToView(student);
    }

    // Adds a mark, or replaces the old one for that subject.
    // Returns null if there is no student with this id.
    public async Task<StudentView?> SetMarkAsync(int studentId, string subject, int score, Period period)
    {
        var student = await db.Students
            .Include(s => s.Marks.Where(m => m.Year == period.Year && m.Term == period.Term))
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student is null) return null;

        // Ignoring case, so "ICT" and "ict" are the same subject
        var mark = student.Marks.FirstOrDefault(m =>
            m.Subject.Equals(subject, StringComparison.OrdinalIgnoreCase));

        if (mark is null)
            student.Marks.Add(new Mark
            {
                Subject = subject, Score = score, Year = period.Year, Term = period.Term
            });
        else
            mark.Score = score;          // EF notices the change

        await db.SaveChangesAsync();
        return ToView(student);
    }

    public async Task<List<ResultRow>> GetResultsAsync(string className, Period period)
    {
        var wanted = className.ToUpperInvariant(); // classes are saved in capitals

        var students = await db.Students
            .AsNoTracking()
            .Include(s => s.Marks.Where(m => m.Year == period.Year && m.Term == period.Term))
            .Where(s => s.ClassName == wanted)
            .ToListAsync();

        return Grading.Rank(students);
    }

    private static StudentView ToView(Student s) =>
        new(s.Id, s.Name, s.ClassName, s.Marks.ToDictionary(m => m.Subject, m => m.Score));
}
