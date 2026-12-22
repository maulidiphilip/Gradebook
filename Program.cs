using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Endpoints;
using SchoolResults.Services;

var builder = WebApplication.CreateBuilder(args);

// The connection string holds your database password, so it is NOT in the code.
// It comes from "user secrets" on your computer (see README.md).
var connectionString = builder.Configuration.GetConnectionString("School")
    ?? throw new InvalidOperationException("Connection string 'School' is missing. See README.md.");

builder.Services.AddDbContext<SchoolContext>(options => options.UseNpgsql(connectionString));

// "Scoped" = a new store for each web request, matching the DbContext.
builder.Services.AddScoped<StudentStore>();

var app = builder.Build();

// On your own computer only: update the tables and add sample students.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SchoolContext>();

    await db.Database.MigrateAsync();
    await SampleData.AddIfEmptyAsync(db);
}

app.MapStudentEndpoints();

app.Run();
