using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SchoolResults.Models;
using Xunit;

namespace SchoolResults.Tests;

// Integration tests: real HTTP requests against the app and PostgreSQL.
public class ApiTests(TestApp app) : IClassFixture<TestApp>
{
    private async Task<HttpClient> LoginAsync(string email, string password = TestApp.Password)
    {
        var client = app.CreateClient(); // remembers cookies, like a browser
        var response = await client.PostAsJsonAsync("/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return client;
    }

    private static async Task<int> AddStudentAsync(HttpClient admin, string className)
    {
        var response = await admin.PostAsJsonAsync("/students", new { name = "Test Student", className });
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetInt32();
    }

    private static async Task<string> AddTeacherAsync(HttpClient admin, string email)
    {
        var response = await admin.PostAsJsonAsync("/teachers", new { email, password = TestApp.Password });
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Visitors_must_log_in()
    {
        var response = await app.CreateClient().GetAsync("/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_can_only_enter_their_own_subject()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var student = await AddStudentAsync(admin, "1A");
        var teacherId = await AddTeacherAsync(admin, "ict@test.local");
        await admin.PostAsJsonAsync($"/teachers/{teacherId}/assignments", new { className = "1A", subject = "ICT" });

        var teacher = await LoginAsync("ict@test.local");
        var allowed = await teacher.PutAsJsonAsync($"/students/{student}/marks/ICT", new { score = 70 });
        var refused = await teacher.PutAsJsonAsync($"/students/{student}/marks/Maths", new { score = 70 });

        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    [Fact]
    public async Task Promotion_keeps_old_results_in_the_old_class()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var student = await AddStudentAsync(admin, "3A");
        await admin.PutAsJsonAsync($"/students/{student}/marks/ICT", new { score = 80 });

        await admin.PostAsJsonAsync("/classes/3A/promote",
            new { fromYear = "2026/27", toYear = "2027/28", toClass = "4A" });

        var old = await admin.GetFromJsonAsync<List<ResultRow>>("/classes/3A/results?year=2026/27&term=1");
        var next = await admin.GetFromJsonAsync<List<ResultRow>>("/classes/4A/results?year=2027/28&term=1");

        Assert.Equal((double?)80, Assert.Single(old!).Average);
        Assert.Null(Assert.Single(next!).Average);
    }

    [Fact]
    public async Task Teacher_password_can_be_changed_and_reset()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var id = await AddTeacherAsync(admin, "pw@test.local");

        var teacher = await LoginAsync("pw@test.local");
        var changed = await teacher.PostAsJsonAsync("/auth/change-password",
            new { currentPassword = TestApp.Password, newPassword = "Changed-Password-1" });
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        await LoginAsync("pw@test.local", "Changed-Password-1");

        var reset = await admin.PostAsJsonAsync($"/teachers/{id}/reset-password",
            new { newPassword = "Reset-Password-1" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        await LoginAsync("pw@test.local", "Reset-Password-1");
    }

    [Fact]
    public async Task Teacher_sees_only_their_own_mark_sheet()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var student = await AddStudentAsync(admin, "2B");
        await admin.PutAsJsonAsync($"/students/{student}/marks/ICT", new { score = 65 });
        var teacherId = await AddTeacherAsync(admin, "sheet@test.local");
        await admin.PostAsJsonAsync($"/teachers/{teacherId}/assignments", new { className = "2B", subject = "ICT" });

        var teacher = await LoginAsync("sheet@test.local");
        var rows = await teacher.GetFromJsonAsync<JsonElement>("/classes/2B/marks/ICT");
        var other = await teacher.GetAsync("/classes/2B/marks/Maths");

        Assert.Equal(65, rows[0].GetProperty("score").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);
    }
}
