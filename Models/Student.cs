namespace SchoolResults.Models;

// Each class below becomes a database table.

public class Student
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string ClassName { get; set; } // the newest class, for example "3A"

    public List<Mark> Marks { get; } = [];
    public List<Enrolment> Enrolments { get; } = []; // class history
}

// "This student was in this class in this school year."
public class Enrolment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public required string Year { get; set; }
    public required string ClassName { get; set; }
}

// One score in one subject, in one term.
public class Mark
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public required string Subject { get; set; }
    public int Score { get; set; }
    public required string Year { get; set; }      // for example "2026/27"
    public int Term { get; set; }                  // 1, 2 or 3
}
