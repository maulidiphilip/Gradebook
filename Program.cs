using SchoolResults.Endpoints;
using SchoolResults.Services;

var builder = WebApplication.CreateBuilder(args);

// Register the store once for the whole app (a "singleton"),
// so every request sees the same students.
// This is dependency injection: endpoints ask for it and ASP.NET Core supplies it.
builder.Services.AddSingleton<StudentStore>();

var app = builder.Build();

// All the URLs are defined in Endpoints/StudentEndpoints.cs
app.MapStudentEndpoints();

app.Run();
