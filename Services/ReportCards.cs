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

    // Describes the layout: header, content and footer on each A4 page
    private byte[] Build(List<Card> cards, Period period)
    {
        var school = config["School:Name"] ?? "School";
        var term = $"Term {period.Term}, {period.Year}";

        return Document.Create(document =>
        {
            foreach (var card in cards)
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(text => text.FontSize(12));

                    page.Header().Column(header =>
                    {
                        header.Item().AlignCenter().Text(school).FontSize(20).Bold();
                        header.Item().AlignCenter().Text($"Report Card - {term}");
                    });

                    page.Content().PaddingVertical(20).Column(body =>
                    {
                        body.Spacing(12);

                        body.Item().Text($"Name: {card.Student.Name}");
                        body.Item().Text($"Class: {card.ClassName}");

                        // Marks table
                        body.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3); // subject is widest
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Header(row =>
                            {
                                row.Cell().BorderBottom(1).Padding(5).Text("Subject").Bold();
                                row.Cell().BorderBottom(1).Padding(5).Text("Score").Bold();
                                row.Cell().BorderBottom(1).Padding(5).Text("Grade").Bold();
                            });

                            foreach (var mark in card.Student.Marks.OrderBy(m => m.Subject))
                            {
                                table.Cell().BorderBottom(0.5f).Padding(5).Text(mark.Subject);
                                table.Cell().BorderBottom(0.5f).Padding(5).Text($"{mark.Score}");
                                table.Cell().BorderBottom(0.5f).Padding(5).Text(Grading.GradeFor(mark.Score));
                            }
                        });

                        var result = card.Result;

                        if (result.Position is null)
                            body.Item().Text("No marks yet.");
                        else
                        {
                            body.Item().Text($"Average: {result.Average:F1} ({result.Grade})").Bold();
                            body.Item().Text($"Position: {result.Position} of {card.Ranked}").Bold();
                        }

                        // Space to write by hand
                        body.Item().PaddingTop(30).Text("Class teacher's comment: ______________________________");
                        body.Item().PaddingTop(20).Text("Head teacher's signature: _____________________________");
                    });

                    page.Footer().AlignCenter().Text($"Printed {DateTime.Now:d MMMM yyyy}").FontSize(9);
                });
            }
        }).GeneratePdf();
    }
}
