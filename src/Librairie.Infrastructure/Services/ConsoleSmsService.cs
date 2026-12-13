using Librairie.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Librairie.Infrastructure.Services;

/// <summary>
/// SMS simulé : le message est écrit dans la console.
/// Pour de vrais SMS, créer une classe (ex. TwilioSmsService) qui implémente ISmsService
/// et la remplacer dans DependencyInjection.cs.
/// </summary>
public class ConsoleSmsService : ISmsService
{
    private readonly ILogger<ConsoleSmsService> _logger;

    public ConsoleSmsService(ILogger<ConsoleSmsService> logger) => _logger = logger;

    public Task SendAsync(string phoneNumber, string message, CancellationToken ct = default)
    {
        _logger.LogWarning("[SMS simulé] À: {Phone} | {Message}", phoneNumber, message);
        return Task.CompletedTask;
    }
}
