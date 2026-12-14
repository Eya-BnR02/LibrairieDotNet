using Librairie.Application.Interfaces;
using Librairie.Infrastructure.Data;
using Librairie.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Librairie.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        services.Configure<SmtpOptions>(config.GetSection("Smtp"));
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<ISmsService, ConsoleSmsService>();

        // Chaque module enregistre ses services ici (ex. services.AddScoped<ILocationService, LocationService>();)

        // Locations
        services.AddScoped<ICatalogueLocation, CatalogueLocationProvisoire>(); // à remplacer par le catalogue réel
        services.AddScoped<ILocationService, LocationService>();
        services.AddHostedService<EcheancesBackgroundService>(); // retards, rappels, expirations

        // Achats
        services.AddScoped<ICatalogueService, CatalogueProvisoire>(); // à remplacer par le catalogue réel
        services.AddScoped<IAchatService, AchatService>();

        return services;
    }
}
