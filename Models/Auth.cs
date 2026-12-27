namespace SchoolResults.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Teacher = "Teacher";
}

// "This teacher teaches this subject to this class in this year."
public class TeachingAssignment
{
    public int Id { get; set; }
    public required string TeacherId { get; set; }
    public required string ClassName { get; set; }
    public required string Subject { get; set; }
    public required string Year { get; set; }
}

// JSON bodies sent to the API
public record LoginRequest(string? Email, string? Password);
public record NewTeacher(string? Email, string? Password);
public record NewAssignment(string? ClassName, string? Subject, string? Year);
public record ChangePassword(string? CurrentPassword, string? NewPassword);
public record ResetPassword(string? NewPassword);
public record NewEnrolment(string? Year, string? ClassName);
public record Promotion(string? FromYear, string? ToYear, string? ToClass);
public record StudentName(string? Name);
