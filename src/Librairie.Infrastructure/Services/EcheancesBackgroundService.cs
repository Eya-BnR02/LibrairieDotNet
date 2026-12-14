using Librairie.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Librairie.Infrastructure.Services;

/// <summary>Tâche automatique : au démarrage puis chaque heure. EN: hourly background job.</summary>
public class EcheancesBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<EcheancesBackgroundService> _logger;

    public EcheancesBackgroundService(IServiceScopeFactory scopes, ILogger<EcheancesBackgroundService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                // Le service de fond est un singleton : il faut un "scope" pour utiliser le DbContext.
                using var scope = _scopes.CreateScope();
                var locations = scope.ServiceProvider.GetRequiredService<ILocationService>();
                await locations.TraiterEcheancesAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Erreur pendant le traitement des échéances.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
