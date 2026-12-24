using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// Report cards show every subject, so only an admin can download them.
public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        var reports = app.MapGroup("")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        reports.MapGet("/students/{id:int}/report-card", async (
            int id, string? year, int? term, ReportCards cards, TermCalendar calendar) =>
        {
            if (calendar.Resolve(year, term) is not { } period) return Results.BadRequest();

            var pdf = await cards.ForStudentAsync(id, period);

            return pdf is null
                ? Results.NotFound()
                : Results.File(pdf, "application/pdf", $"report-card-{id}.pdf");
        });

        reports.MapGet("/classes/{className}/report-cards", async (
            string className, string? year, int? term, ReportCards cards, TermCalendar calendar) =>
        {
            if (calendar.Resolve(year, term) is not { } period) return Results.BadRequest();

            var pdf = await cards.ForClassAsync(className, period);

            return pdf is null
                ? Results.NotFound()
                : Results.File(pdf, "application/pdf", "class-report-cards.pdf");
        });
    }
}
