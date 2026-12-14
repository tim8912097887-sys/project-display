using book_store.api.Models;
using book_store.api.Constants;
using Microsoft.AspNetCore.Identity;

namespace book_store.api.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        // Seed Roles
        string[] roles =
        [
            AppRoles.Admin,
            AppRoles.Member
        ];

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole(role));

            EnsureSucceeded(result, $"Create role: {role}");
        }

        // Read Admin credentials from configuration
        var email = "admin@example.com";
        var password = "Admin1234";

        // Find or create Admin account
        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                admin,
                password);

            EnsureSucceeded(createResult, "Create admin account");
        }

        // Ensure Admin role assignment
        if (!await userManager.IsInRoleAsync(
            admin,
            AppRoles.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin,
                AppRoles.Admin);

            EnsureSucceeded(roleResult, "Assign Admin role");
        }
    }

    private static void EnsureSucceeded(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(e => e.Description));

        throw new InvalidOperationException(
            $"{operation} failed: {errors}");
    }
}