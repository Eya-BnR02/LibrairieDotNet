using Librairie.Domain.Entities;

namespace Librairie.Application.Interfaces;

public record ArticlePanier(int LigneId, ArticleCatalogue Article, int Quantite)
{
    public decimal SousTotal => Article.Prix * Quantite;
}

public record Resultat(bool Succes, string Message, int? CommandeId = null)
{
    public static Resultat Ok(string message, int? id = null) => new(true, message, id);
    public static Resultat Echec(string message) => new(false, message);
}

public interface IAchatService
{
    Task<List<ArticlePanier>> PanierAsync(string userId);
    Task<Resultat> AjouterAsync(string userId, int livreId, FormatLivre format);
    Task ModifierQuantiteAsync(string userId, int ligneId, int quantite);
    Task<Resultat> PayerAsync(string userId, decimal totalAffiche);

    Task<List<Commande>> CommandesAsync(string userId);
    /// <summary>userId null = accès admin (toutes les commandes).</summary>
    Task<Commande?> CommandeAsync(int id, string? userId);
    Task<List<LigneCommande>> BibliothequeAsync(string userId);

    Task<List<Commande>> RechercherAsync(StatutCommande? statut, string? q);
    Task<Resultat> ChangerStatutAsync(int id, StatutCommande nouveau);
}
