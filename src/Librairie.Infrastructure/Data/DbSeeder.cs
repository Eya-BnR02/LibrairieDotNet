using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Librairie.Infrastructure.Data;

public static class DbSeeder
{
    /// <summary>Applique les migrations, crée les rôles et le compte admin (si configuré).</summary>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<AppDbContext>();

        if (!db.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "Aucune migration trouvée. Lancez Lancer.bat, ou la commande : " +
                "dotnet ef migrations add InitialCreate -p src/Librairie.Infrastructure -s src/Librairie.Web -o Data/Migrations");
        }

        await db.Database.MigrateAsync();

        // Catalogue de démonstration (développement seulement, si le catalogue est vide).
        var env = sp.GetRequiredService<IHostEnvironment>();
        if (env.IsDevelopment())
            await CatalogueSeeder.SeedAsync(db, env.ContentRootPath);

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Admin",
            LastName = "Librairie",
            PhoneNumber = config["SeedAdmin:Phone"],
            EmailConfirmed = true,
            PhoneNumberConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, Roles.Admin);
    }
}
