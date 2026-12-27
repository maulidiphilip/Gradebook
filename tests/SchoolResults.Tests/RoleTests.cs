using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SchoolResults.Models;
using Xunit;

namespace SchoolResults.Tests;

// Proves that teachers cannot interfere with each other's classes.
public class RoleTests(TestApp app) : IClassFixture<TestApp>
{
    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = app.CreateClient();
        var response = await client.PostAsJsonAsync("/auth/login", new { email, password = TestApp.Password });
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

    private static Task<HttpResponseMessage> AssignAsync(HttpClient admin, string teacherId, string className) =>
        admin.PostAsJsonAsync($"/teachers/{teacherId}/assignments", new { className, subject = "ICT" });

    [Fact]
    public async Task Two_teachers_of_one_subject_cannot_touch_each_others_classes()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var junior = await AddStudentAsync(admin, "1X");
        var senior = await AddStudentAsync(admin, "3X");
        var juniorId = await AddTeacherAsync(admin, "junior@test.local");
        var seniorId = await AddTeacherAsync(admin, "senior@test.local");
        await AssignAsync(admin, juniorId, "1X");
        await AssignAsync(admin, seniorId, "3X");

        var teacher = await LoginAsync("senior@test.local");

        var own = await teacher.PutAsJsonAsync($"/students/{senior}/marks/ICT", new { score = 70 });
        var write = await teacher.PutAsJsonAsync($"/students/{junior}/marks/ICT", new { score = 70 });
        var sheet = await teacher.GetAsync("/classes/1X/marks/ICT");
        var results = await teacher.GetAsync("/classes/1X/results?subject=ICT");
        var overall = await teacher.GetAsync("/classes/3X/results");

        Assert.Equal(HttpStatusCode.NoContent, own.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, sheet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, results.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, overall.StatusCode); // other subjects stay private
    }

    [Fact]
    public async Task A_class_and_subject_has_only_one_teacher()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var first = await AddTeacherAsync(admin, "first@test.local");
        var second = await AddTeacherAsync(admin, "second@test.local");

        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(admin, first, "4X")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AssignAsync(admin, second, "4X")).StatusCode);
    }

    [Fact]
    public async Task Teacher_results_count_their_subject_only()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var student = await AddStudentAsync(admin, "5X");
        await admin.PutAsJsonAsync($"/students/{student}/marks/ICT", new { score = 80 });
        await admin.PutAsJsonAsync($"/students/{student}/marks/Maths", new { score = 20 });
        await AssignAsync(admin, await AddTeacherAsync(admin, "five@test.local"), "5X");

        var teacher = await LoginAsync("five@test.local");
        var rows = await teacher.GetFromJsonAsync<List<ResultRow>>("/classes/5X/results?subject=ICT");

        Assert.Equal((double?)80, Assert.Single(rows!).Average);
    }

    [Fact]
    public async Task Teacher_cannot_use_admin_actions()
    {
        var admin = await LoginAsync(TestApp.AdminEmail);
        var student = await AddStudentAsync(admin, "6X");
        await AddTeacherAsync(admin, "plain@test.local");
        var teacher = await LoginAsync("plain@test.local");

        HttpResponseMessage[] refused =
        [
            await teacher.GetAsync("/teachers"),
            await teacher.PostAsJsonAsync("/students", new { name = "X", className = "6X" }),
            await teacher.PutAsJsonAsync($"/students/{student}", new { name = "Changed" }),
            await teacher.DeleteAsync($"/students/{student}"),
            await teacher.GetAsync($"/students/{student}/report-card"),
            await teacher.GetAsync("/classes/6X/report-cards"),
        ];

        Assert.All(refused, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
    }
}
