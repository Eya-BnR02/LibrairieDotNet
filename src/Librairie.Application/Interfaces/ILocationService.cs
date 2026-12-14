using Librairie.Domain.Entities;

namespace Librairie.Application.Interfaces;

/// <summary>Un livre de la page « Louer » avec sa disponibilité pour le client connecté.</summary>
public record OffreLocation(ArticleLocation Article, int Disponibles, bool EnAttente);

/// <summary>Règles métier des locations. EN: rental business rules.</summary>
public interface ILocationService
{
    // ----- Client -----
    Task<List<OffreLocation>> OffresAsync(string userId);
    Task<Resultat> LouerAsync(string userId, int livreId, FormatLivre format, int dureeJours);
    Task<Resultat> ProlongerAsync(int id, string userId);
    Task<Resultat> MePrevenirAsync(string userId, int livreId);
    Task<List<Location>> MesLocationsAsync(string userId);

    // ----- Employé / Admin -----
    Task<List<Location>> RechercherAsync(StatutLocation? statut, string? q);
    Task<Resultat> ValiderAsync(int id);
    Task<Resultat> RetirerAsync(int id);
    Task<Resultat> RetournerAsync(int id);
    /// <summary>userId null = annulation par le personnel.</summary>
    Task<Resultat> AnnulerAsync(int id, string? userId);
    Task<Resultat> EncaisserPenaliteAsync(int id);
    Task<Resultat> AnnulerPenaliteAsync(int id);

    // ----- Tâche automatique : retards, expirations, rappels -----
    Task TraiterEcheancesAsync(CancellationToken ct = default);

    /// <summary>Pour le lecteur en ligne (Sharaf) : ce client a-t-il un accès numérique valide ?</summary>
    Task<bool> AAccesNumeriqueAsync(string userId, int livreId);
}
