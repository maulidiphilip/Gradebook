namespace SchoolResults.Models;

// Each class below becomes a database table.

// One student. "Id" is filled in by the database.
public class Student
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string ClassName { get; set; } // for example "2A"

    // One student has many marks
    public List<Mark> Marks { get; } = [];
}

// One score in one subject.
public class Mark
{
    public int Id { get; set; }
    public int StudentId { get; set; }             // which student it belongs to
    public required string Subject { get; set; }
    public int Score { get; set; }
}
