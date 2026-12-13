namespace Librairie.Application.Interfaces;

public interface ISmsService
{
    /// <param name="phoneNumber">Numéro au format international, ex. +21612345678</param>
    Task SendAsync(string phoneNumber, string message, CancellationToken ct = default);
}
