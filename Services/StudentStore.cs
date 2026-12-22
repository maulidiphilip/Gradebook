using SchoolResults.Models;

namespace SchoolResults.Services;

// Keeps students in memory. Everything resets when the app stops.
// A database will replace this class in a later feature.
public class StudentStore
{
    private readonly List<Student> _students = [];

    // Web requests can arrive at the same time. "lock" lets only one of them
    // read or change the list at once.
    private readonly Lock _lock = new();

    private int _nextId = 1;

    public StudentStore()
    {
        // MADE-UP sample data. Never put real student records in a public repo.
        Seed("Student One", "2A", ("Maths", 72), ("English", 65), ("ICT", 88));
        Seed("Student Two", "2A", ("Maths", 75), ("English", 75), ("ICT", 75));
        Seed("Student Three", "2A", ("Maths", 55), ("English", 68), ("ICT", 60));
        Seed("Student Four", "2A"); // no marks yet
    }

    public List<StudentView> GetAll()
    {
        lock (_lock)
        {
            return _students.Select(ToView).ToList();
        }
    }

    public StudentView Add(string name, string className)
    {
        lock (_lock)
        {
            return ToView(Create(name, className));
        }
    }

    // Adds a mark, or replaces the old one for that subject.
    // Returns null if there is no student with this id.
    public StudentView? SetMark(int studentId, string subject, int score)
    {
        lock (_lock)
        {
            var student = _students.FirstOrDefault(s => s.Id == studentId);
            if (student is null) return null;

            student.Marks[subject] = score;
            return ToView(student);
        }
    }

    public List<ResultRow> GetResults(string className)
    {
        lock (_lock)
        {
            var inClass = _students.Where(s =>
                s.ClassName.Equals(className, StringComparison.OrdinalIgnoreCase));

            return Grading.Rank(inClass);
        }
    }

    // ----- private helpers -----

    private Student Create(string name, string className)
    {
        var student = new Student { Id = _nextId++, Name = name, ClassName = className };
        _students.Add(student);
        return student;
    }

    private void Seed(string name, string className, params (string Subject, int Score)[] marks)
    {
        var student = Create(name, className);
        foreach (var (subject, score) in marks) student.Marks[subject] = score;
    }

    // Returns a COPY, so nothing outside the lock can touch the real data.
    private static StudentView ToView(Student s) =>
        new(s.Id, s.Name, s.ClassName, new Dictionary<string, int>(s.Marks));
}
