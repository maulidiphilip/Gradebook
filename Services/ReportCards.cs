using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SchoolResults.Data;
using SchoolResults.Models;

namespace SchoolResults.Services;

// Builds report cards as PDF files using the QuestPDF library.
public class ReportCards(SchoolContext db, IConfiguration config)
{
    // Everything needed to print one page
    private record Card(Student Student, string ClassName, ResultRow Result, int Ranked);

    // One student's card. Returns null if the student does not exist.
    public async Task<byte[]?> ForStudentAsync(int studentId, Period period)
    {
        // the class the student was in THAT year
        var className = await db.Enrolments
            .Where(e => e.StudentId == studentId && e.Year == period.Year)
            .Select(e => e.ClassName)
            .FirstOrDefaultAsync();

        if (className is null) return null;

        // The whole class is loaded, because a position depends on classmates
        var cards = await LoadClassAsync(className, period);
        return Build(cards.Where(c => c.Student.Id == studentId).ToList(), period);
    }

    // One PDF with a page per student. Returns null for an empty class.
    public async Task<byte[]?> ForClassAsync(string className, Period period)
    {
        var cards = await LoadClassAsync(className.ToUpperInvariant(), period);
        return cards.Count == 0 ? null : Build(cards, period);
    }

    private async Task<List<Card>> LoadClassAsync(string className, Period period)
    {
        var students = await db.Students
            .AsNoTracking()
            .Include(s => s.Marks.Where(m => m.Year == period.Year && m.Term == period.Term))
            .Where(s => s.Enrolments.Any(e => e.Year == period.Year && e.ClassName == className))
            .ToListAsync();

        var results = Grading.Rank(students); // same rules as the results page
        var ranked = results.Count(r => r.Position is not null);
        var byId = students.ToDictionary(s => s.Id);

        return results.Select(r => new Card(byId[r.StudentId], className, r, ranked)).ToList();
    }

    // The same colours as the web app
    private const string Dark = "#0B2F27", Brand = "#0D6E55", Soft = "#E2F1EB",
        Amber = "#F2B33D", Line = "#DBE4E1", Muted = "#5D6F69", Page = "#F2F6F4",
        Bad = "#B3261E", BadSoft = "#FBE3E1", White = "#FFFFFF";

    // One A4 page per student
    private byte[] Build(List<Card> cards, Period period)
    {
        var school = config["School:Name"] ?? "School";
        var term = $"Term {period.Term}, {period.Year}";
        var key = GradeKey();

        return Document.Create(document =>
        {
            foreach (var card in cards)
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(32);
                    page.DefaultTextStyle(text => text.FontSize(11).FontColor(Dark));

                    // The green title band
                    page.Header().Background(Dark).CornerRadius(10).Padding(18).Row(row =>
                    {
                        row.ConstantItem(42).Height(42).Background(Amber).CornerRadius(8)
                            .AlignCenter().AlignMiddle().Text("SR").FontSize(16).Bold();
                        row.RelativeItem().PaddingLeft(14).Column(title =>
                        {
                            title.Item().Text(school).FontSize(18).Bold().FontColor(White);
                            title.Item().Text("Student report card").FontColor(Soft);
                        });
                        row.ConstantItem(130).AlignRight().AlignMiddle()
                            .Text(term).Bold().FontColor(White);
                    });

                    page.Content().PaddingVertical(16).Column(body =>
                    {
                        body.Spacing(14);

                        // Who the card is for
                        body.Item().Row(row =>
                        {
                            row.Spacing(10);
                            Tile(row.RelativeItem(3), "Student", card.Student.Name);
                            Tile(row.RelativeItem(), "Class", card.ClassName);
                        });

                        // Marks table
                        body.Item().Border(1).BorderColor(Line).CornerRadius(8).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3); // subject is widest
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Header(header =>
                            {
                                foreach (var title in new[] { "Subject", "Score", "Grade" })
                                    header.Cell().Background(Soft).Padding(8).Text(title).Bold();
                            });

                            var odd = false;
                            foreach (var mark in card.Student.Marks.OrderBy(m => m.Subject))
                            {
                                var shade = odd ? Page : White; // striped rows are easier to read
                                odd = !odd;
                                var grade = Grading.GradeFor(mark.Score);

                                table.Cell().Background(shade).Padding(7).Text(mark.Subject);
                                table.Cell().Background(shade).Padding(7).Text($"{mark.Score}");
                                table.Cell().Background(shade).Padding(5).AlignLeft().Width(34)
                                    .Background(grade == "F" ? BadSoft : Soft).CornerRadius(5)
                                    .PaddingVertical(2).AlignCenter()
                                    .Text(grade).Bold().FontColor(grade == "F" ? Bad : Brand);
                            }
                        });

                        var result = card.Result;

                        if (result.Position is null)
                            body.Item().Text("No marks have been entered for this term.").FontColor(Muted);
                        else
                            body.Item().Row(row =>
                            {
                                row.Spacing(10);
                                Tile(row.RelativeItem(), "Average", $"{result.Average:F1}");
                                Tile(row.RelativeItem(), "Overall grade", result.Grade ?? "-");
                                Tile(row.RelativeItem(), "Position", $"{result.Position} of {card.Ranked}");
                            });

                        body.Item().Text($"Grade key:  {key}").FontSize(9).FontColor(Muted);

                        // Space to write by hand
                        foreach (var who in new[] { "Class teacher's comment", "Head teacher's comment" })
                            body.Item().Border(1).BorderColor(Line).CornerRadius(8).Padding(10)
                                .Height(48).Text(who).FontSize(9).FontColor(Muted);

                        body.Item().PaddingTop(16).Row(row =>
                        {
                            row.Spacing(30);
                            foreach (var who in new[] { "Head teacher's signature", "Parent or guardian" })
                                row.RelativeItem().BorderTop(1).BorderColor(Muted).PaddingTop(4)
                                    .Text(who).FontSize(9).FontColor(Muted);
                        });
                    });

                    page.Footer().BorderTop(1).BorderColor(Line).PaddingTop(6).AlignCenter()
                        .Text($"School Results  |  Printed {DateTime.Now:d MMMM yyyy}")
                        .FontSize(8).FontColor(Muted);
                });
            }
        }).GeneratePdf();
    }

    // A small labelled box, like the cards in the app
    private static void Tile(IContainer space, string label, string value) =>
        space.Border(1).BorderColor(Line).CornerRadius(8).Padding(10).Column(column =>
        {
            column.Item().Text(label).FontSize(9).FontColor(Muted);
            column.Item().Text(value).FontSize(16).Bold();
        });

    // Worked out from Grading.GradeFor, so it stays right if you change the boundaries
    private static string GradeKey()
    {
        var parts = Enumerable.Range(0, 101)
            .GroupBy(score => Grading.GradeFor(score))
            .OrderByDescending(group => group.Min())
            .Select(group => $"{group.Key} = {group.Min()}-{group.Max()}");

        return string.Join("   ", parts);
    }
}
