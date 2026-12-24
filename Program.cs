using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using SchoolResults.Data;
using SchoolResults.Endpoints;
using SchoolResults.Services;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF's free Community licence. Check that you qualify: questpdf.com
QuestPDF.Settings.License = LicenseType.Community;

// The connection string holds your database password, so it is NOT in the code.
var connectionString = builder.Configuration.GetConnectionString("School")
    ?? throw new InvalidOperationException("Connection string 'School' is missing. See README.md.");

builder.Services.AddDbContext<SchoolContext>(options => options.UseNpgsql(connectionString));

// Users, roles and password rules
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 10;
    })
    .AddEntityFrameworkStores<SchoolContext>();

// The login cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;                     // JavaScript cannot read it
    options.Cookie.SameSite = SameSiteMode.Strict;      // other websites cannot use it
    options.ExpireTimeSpan = TimeSpan.FromHours(8);

    // This is an API: answer with a status code, not a redirect to a login page
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();

builder.Services.AddScoped<StudentStore>();
builder.Services.AddScoped<TeacherAccess>();
builder.Services.AddScoped<ReportCards>();
builder.Services.AddSingleton<TermCalendar>();

var app = builder.Build();

// On your own computer only: update tables, add the admin and sample students
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SchoolContext>();

    await db.Database.MigrateAsync();
    await AccountSetup.RunAsync(scope.ServiceProvider, app.Configuration);
    await SampleData.AddIfEmptyAsync(db);
}

// Order matters: first find out WHO you are, then what you MAY do
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapStudentEndpoints();
app.MapReportEndpoints();

app.Run();
