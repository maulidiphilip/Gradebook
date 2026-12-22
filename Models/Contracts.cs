namespace SchoolResults.Models;

// The shapes of the JSON that comes in and goes out.
// A "record" is a short way to declare a class that only holds data.

// Body of POST /students
public record NewStudent(string? Name, string? ClassName);

// Body of PUT /students/{id}/marks/{subject}
// "int?" lets us tell "no score sent" apart from a real score of 0.
public record NewMark(int? Score);

// A student as returned by the API
public record StudentView(int Id, string Name, string ClassName, Dictionary<string, int> Marks);

// One line of a class ranking.
// Position, Average and Grade are null when a student has no marks yet.
public record ResultRow(int? Position, int StudentId, string Name, double? Average, string? Grade);
