using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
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

// If the database blinks (a restart, a network drop) the query is tried again
builder.Services.AddDbContext<SchoolContext>(options =>
    options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()));

// Nothing this API accepts is big, so refuse large requests early
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64 * 1024);

// Errors are answered without leaking details of the code
builder.Services.AddProblemDetails();

// Slows down password guessing: a limit per network address, on top of account lockout.
// A whole school may share one address, so the limit is not too tight.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("sign-in", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                .GetValue("RateLimit:SignInPerMinute", 30),
            Window = TimeSpan.FromMinutes(1)
        }));
});

// Users, roles and password rules
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 10;
    })
    .AddEntityFrameworkStores<SchoolContext>()
    .AddDefaultTokenProviders(); // needed to reset passwords

// After a password change, other logged-in devices are signed out within a minute
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// Keep cookie encryption keys on disk in deployment, so restarts don't log everyone out
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrEmpty(keysPath))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// The login cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;                     // JavaScript cannot read it
    options.Cookie.SameSite = SameSiteMode.Strict;      // other websites cannot use it
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    // In production the cookie is only ever sent over HTTPS
    if (builder.Environment.IsProduction())
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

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
builder.Services.AddScoped<ClassHistory>();

var app = builder.Build();

// On every start: update the tables and make sure an admin exists
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<SchoolContext>();

    await db.Database.MigrateAsync();

    // Emergency command for a forgotten password (see README.md)
    if (args is ["reset-password", var email])
    {
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByEmailAsync(email);
        var password = Environment.GetEnvironmentVariable("NEW_PASSWORD");

        if (user is null || string.IsNullOrEmpty(password))
        {
            Console.WriteLine("Unknown email, or NEW_PASSWORD is not set.");
            Environment.ExitCode = 1;
            return;
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, password);
        await users.SetLockoutEndDateAsync(user, null);

        Console.WriteLine(result.Succeeded
            ? "Password changed."
            : string.Join(" ", result.Errors.Select(e => e.Description)));
        Environment.ExitCode = result.Succeeded ? 0 : 1;
        return;
    }

    await AccountSetup.RunAsync(services, app.Configuration);

    // Made-up students, on your own computer only
    if (app.Environment.IsDevelopment())
        await SampleData.AddIfEmptyAsync(db);

    var history = services.GetRequiredService<ClassHistory>();
    await history.BackfillAsync(services.GetRequiredService<TermCalendar>().Current.Year);
}

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    // Tell browsers not to guess file types, not to frame us, and not to keep pupil data
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.XFrameOptions = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    headers.CacheControl = "no-store";

    try
    {
        await next();
    }
    // Two people saving the same thing at the same moment: the database refuses one
    catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation })
    {
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(new { error = "Someone else just saved this. Please reload." });
    }
});

app.UseRateLimiter();

// Order matters: first find out WHO you are, then what you MAY do
app.UseAuthentication();
app.UseAuthorization();

// For monitoring: is the app up, and can it reach the database?
app.MapGet("/health", async (SchoolContext db) =>
    await db.Database.CanConnectAsync() ? Results.Ok() : Results.StatusCode(503));

app.MapAuthEndpoints();
app.MapStudentEndpoints();
app.MapReportEndpoints();
app.MapMarkSheetEndpoints();

app.Run();

// Lets the test project start the app
public partial class Program;
