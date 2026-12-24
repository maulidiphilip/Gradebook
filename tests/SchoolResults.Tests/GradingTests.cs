using SchoolResults.Models;
using SchoolResults.Services;
using Xunit;

namespace SchoolResults.Tests;

// Unit tests: the ranking rules alone, with no database.
public class GradingTests
{
    private static Student Make(int id, params int[] scores)
    {
        var student = new Student { Id = id, Name = $"S{id}", ClassName = "2A" };
        for (var i = 0; i < scores.Length; i++)
            student.Marks.Add(new Mark { Subject = $"Sub{i}", Score = scores[i], Year = "2026/27", Term = 1 });
        return student;
    }

    [Fact]
    public void Ties_share_a_position_and_the_next_is_skipped()
    {
        var rows = Grading.Rank([Make(1, 90), Make(2, 75), Make(3, 75), Make(4, 40)]);

        Assert.Equal(new int?[] { 1, 2, 2, 4 }, rows.Select(r => r.Position).ToArray());
    }

    [Fact]
    public void A_student_without_marks_is_last_with_no_position()
    {
        var rows = Grading.Rank([Make(1), Make(2, 0)]);

        Assert.Equal(2, rows[0].StudentId);
        Assert.Null(rows[1].Position);
        Assert.Null(rows[1].Grade);
    }
}
