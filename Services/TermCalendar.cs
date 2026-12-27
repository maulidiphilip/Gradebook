using System.Text.RegularExpressions;

namespace SchoolResults.Services;

// One term of one school year, for example ("2026/27", 1)
public record Period(string Year, int Term);

// Knows the current term and checks the ones people ask for.
public class TermCalendar(IConfiguration config)
{
    // Read from appsettings.json
    public Period Current =>
        Check(config["School:Year"], config.GetValue<int>("School:Term"))
        ?? throw new InvalidOperationException(
            "Set School:Year (like 2026/27) and School:Term (1 to 3) in appsettings.json.");

    // Missing values mean "the current one". Returns null if invalid.
    public Period? Resolve(string? year, int? term) =>
        Check(year ?? Current.Year, term ?? Current.Term);

    private static Period? Check(string? year, int term) =>
        year is not null && Regex.IsMatch(year, @"^[0-9]{4}/[0-9]{2}\z") &&
        // the two halves must follow each other: 2026/27, never 2026/99
        (int.Parse(year[..4]) + 1) % 100 == int.Parse(year[5..]) && term is >= 1 and <= 3
            ? new Period(year, term)
            : null;
}
