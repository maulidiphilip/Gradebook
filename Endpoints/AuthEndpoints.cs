using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Data;
using SchoolResults.Models;
using SchoolResults.Services;

namespace SchoolResults.Endpoints;

// Logging in and out, and the admin's teacher management.
// There is NO public sign-up: only the admin creates accounts.
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/auth/login", async (LoginRequest input, SignInManager<IdentityUser> signIn) =>
        {
            if (string.IsNullOrEmpty(input.Email) || string.IsNullOrEmpty(input.Password))
                return Results.BadRequest(new { error = "email and password are required" });

            // On success this sends back a login cookie.
            // lockoutOnFailure locks the account after repeated wrong passwords.
            var result = await signIn.PasswordSignInAsync(
                input.Email, input.Password, isPersistent: false, lockoutOnFailure: true);

            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        }).RequireRateLimiting("sign-in");

        app.MapPost("/auth/logout", async (SignInManager<IdentityUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        // Any logged-in user can change their own password
        app.MapPost("/auth/change-password", async (
            ChangePassword input, ClaimsPrincipal principal,
            UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null) return Results.Unauthorized();

            var result = await users.ChangePasswordAsync(
                user, input.CurrentPassword ?? "", input.NewPassword ?? "");

            if (!result.Succeeded)
                return Results.BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            await signIn.RefreshSignInAsync(user); // stay logged in here
            return Results.NoContent();
        }).RequireAuthorization().RequireRateLimiting("sign-in");

        // Who am I?
        app.MapGet("/auth/me", (ClaimsPrincipal user) => new
        {
            email = user.Identity!.Name,
            roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value)
        }).RequireAuthorization();

        // Every URL starting with /teachers is for admins only
        var teachers = app.MapGroup("/teachers")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        // A teacher forgot their password: the admin sets a new one
        teachers.MapPost("/{id}/reset-password", async (
            string id, ResetPassword input, UserManager<IdentityUser> users) =>
        {
            var teacher = await users.FindByIdAsync(id);
            if (teacher is null || !await users.IsInRoleAsync(teacher, Roles.Teacher))
                return Results.NotFound();

            var token = await users.GeneratePasswordResetTokenAsync(teacher);
            var result = await users.ResetPasswordAsync(teacher, token, input.NewPassword ?? "");

            if (!result.Succeeded)
                return Results.BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            // Also unlock the account after too many wrong attempts
            await users.SetLockoutEndDateAsync(teacher, null);
            await users.ResetAccessFailedCountAsync(teacher);
            return Results.NoContent();
        });

        // List teachers and what they teach
        teachers.MapGet("/", async (UserManager<IdentityUser> users, SchoolContext db) =>
        {
            var list = await users.GetUsersInRoleAsync(Roles.Teacher);
            var assignments = await db.Assignments.AsNoTracking().ToListAsync();

            return list.Select(t => new
            {
                t.Id,
                t.Email,
                assignments = assignments.Where(a => a.TeacherId == t.Id)
                    .Select(a => new { a.Id, a.ClassName, a.Subject, a.Year })
            });
        });

        // Create a teacher account
        teachers.MapPost("/", async (NewTeacher input, UserManager<IdentityUser> users) =>
        {
            if (string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrEmpty(input.Password))
                return Results.BadRequest(new { error = "email and password are required" });

            var email = input.Email.Trim();
            var teacher = new IdentityUser { UserName = email, Email = email };
            var result = await users.CreateAsync(teacher, input.Password);

            if (!result.Succeeded)
                return Results.BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            await users.AddToRoleAsync(teacher, Roles.Teacher);
            return Results.Created($"/teachers/{teacher.Id}", new { teacher.Id, teacher.Email });
        });

        // Give a teacher a class and subject
        teachers.MapPost("/{id}/assignments", async (
            string id, NewAssignment input, UserManager<IdentityUser> users, SchoolContext db,
            TermCalendar calendar) =>
        {
            if (calendar.Resolve(input.Year, 1) is not { } period)
                return Results.BadRequest(new { error = "year must look like 2026/27" });

            var className = input.ClassName?.Trim().ToUpperInvariant();
            var subject = input.Subject?.Trim();

            if (string.IsNullOrEmpty(className) || className.Length > 10 ||
                string.IsNullOrEmpty(subject) || subject.Length > 50)
                return Results.BadRequest(new { error = "className (max 10) and subject (max 50) are required" });

            var teacher = await users.FindByIdAsync(id);
            if (teacher is null || !await users.IsInRoleAsync(teacher, Roles.Teacher))
                return Results.NotFound();

            // ONE owner for each class and subject in a year, so teachers never overlap
            var wanted = subject.ToLower();
            var ownerId = await db.Assignments
                .Where(a => a.ClassName == className && a.Year == period.Year &&
                            a.Subject.ToLower() == wanted)
                .Select(a => a.TeacherId)
                .FirstOrDefaultAsync();

            if (ownerId is not null)
            {
                var owner = await users.FindByIdAsync(ownerId);
                return Results.Conflict(new
                {
                    error = ownerId == id
                        ? "This teacher already has that class."
                        : $"{subject} for {className} belongs to {owner?.Email}. Remove it from them first."
                });
            }

            var assignment = new TeachingAssignment { TeacherId = id, ClassName = className, Subject = subject, Year = period.Year };
            db.Assignments.Add(assignment);
            await db.SaveChangesAsync();

            return Results.Ok(new { assignment.Id, assignment.ClassName, assignment.Subject, assignment.Year });
        });

        // A teacher left the school. Their assignments go too; the marks they entered stay.
        teachers.MapDelete("/{id}", async (string id, UserManager<IdentityUser> users) =>
        {
            var teacher = await users.FindByIdAsync(id);

            // Only teacher accounts can be removed here, never an admin
            if (teacher is null || !await users.IsInRoleAsync(teacher, Roles.Teacher) ||
                await users.IsInRoleAsync(teacher, Roles.Admin))
                return Results.NotFound();

            var result = await users.DeleteAsync(teacher);
            return result.Succeeded ? Results.NoContent() : Results.Conflict();
        });

        // Remove an assignment
        teachers.MapDelete("/{id}/assignments/{assignmentId:int}",
            async (string id, int assignmentId, SchoolContext db) =>
        {
            var deleted = await db.Assignments
                .Where(a => a.Id == assignmentId && a.TeacherId == id)
                .ExecuteDeleteAsync();

            return deleted == 0 ? Results.NotFound() : Results.NoContent();
        });
    }
}
