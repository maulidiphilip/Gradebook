namespace SchoolResults.Models;

// The two kinds of user. Constants avoid spelling mistakes.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Teacher = "Teacher";
}

// A database table: "this teacher teaches this subject to this class".
public class TeachingAssignment
{
    public int Id { get; set; }
    public required string TeacherId { get; set; } // the user's id
    public required string ClassName { get; set; }
    public required string Subject { get; set; }
}

// JSON bodies sent to the API
public record LoginRequest(string? Email, string? Password);
public record NewTeacher(string? Email, string? Password);
public record NewAssignment(string? ClassName, string? Subject);
