using SchoolResults.Models;

namespace SchoolResults.Services;

// The school's rules live here, away from the web code.
public static class Grading
{
    // CHANGE THESE to your school's real grade boundaries.
    public static string GradeFor(double average) => average switch
    {
        >= 75 => "A",
        >= 65 => "B",
        >= 50 => "C",
        >= 40 => "D",
        _ => "F"
    };

    // Ranks students from highest to lowest average.
    // Equal averages share a position and the next one is skipped: 1, 2, 2, 4.
    public static List<ResultRow> Rank(IEnumerable<Student> students)
    {
        // 1. Work out each average, rounded to 1 decimal place, so that two
        //    students who SEE the same average also get the same position.
        //    The average only counts subjects that have a mark.
        var scored = students
            .Select(s => (
                Student: s,
                Average: s.Marks.Count == 0
                    ? (double?)null
                    : Math.Round(s.Marks.Average(m => m.Score), 1, MidpointRounding.AwayFromZero)))
            .OrderByDescending(x => x.Average)   // students with no marks (null) go last
            .ThenBy(x => x.Student.Name)         // tied students are listed A to Z
            .ToList();

        // 2. Give out positions.
        var rows = new List<ResultRow>();

        for (var i = 0; i < scored.Count; i++)
        {
            var (student, average) = scored[i];

            if (average is null)
            {
                rows.Add(new ResultRow(null, student.Id, student.Name, null, null));
                continue;
            }

            // Same average as the row above: copy its position.
            // Otherwise the position is the row number (i starts at 0, so add 1).
            var position = i > 0 && scored[i - 1].Average == average
                ? rows[i - 1].Position
                : i + 1;

            rows.Add(new ResultRow(position, student.Id, student.Name, average, GradeFor(average.Value)));
        }

        return rows;
    }
}
