using Microsoft.AspNetCore.Identity;
using SchoolResults.Models;

namespace SchoolResults.Data;

// Creates the roles and the first admin account.
public static class AccountSetup
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration config)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Teacher })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        // Already have an admin? Nothing more to do.
        if ((await users.GetUsersInRoleAsync(Roles.Admin)).Count > 0) return;

        // Read from user secrets, never written in the code
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException("Set Admin:Email and Admin:Password. See README.md.");

        var admin = new IdentityUser { UserName = email, Email = email };
        var result = await users.CreateAsync(admin, password); // the password is hashed

        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Could not create admin: " + string.Join(" ", result.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(admin, Roles.Admin);
    }
}
