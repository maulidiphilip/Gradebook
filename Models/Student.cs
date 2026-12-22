namespace SchoolResults.Models;

// One student and the marks entered for them.
public class Student
{
    public required int Id { get; init; }          // unique number given by the app
    public required string Name { get; init; }
    public required string ClassName { get; init; } // for example "2A"

    // Subject name -> score. A dictionary allows only ONE score per subject,
    // and ignoring case means "ICT" and "ict" are the same subject.
    public Dictionary<string, int> Marks { get; } = new(StringComparer.OrdinalIgnoreCase);
}
