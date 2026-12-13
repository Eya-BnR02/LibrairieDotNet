using System.ComponentModel.DataAnnotations;
using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;

namespace Librairie.Web.ViewModels;

public class PaiementViewModel
{
    // Aucune donnée de carte n'est enregistrée : le paiement est simulé.
    [Required(ErrorMessage = "Saisissez le numéro de carte.")]
    [Display(Name = "Numéro de carte")]
    public string NumeroCarte { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez la date d'expiration.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])/\d{2}$", ErrorMessage = "Format attendu : MM/AA.")]
    [Display(Name = "Expiration (MM/AA)")]
    public string Expiration { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez le code de sécurité.")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "3 chiffres.")]
    [Display(Name = "CVC")]
    public string Cvc { get; set; } = string.Empty;

    public decimal Total { get; set; }
    public List<ArticlePanier> Articles { get; set; } = new();
}

public class CommandesAdminViewModel
{
    public StatutCommande? Statut { get; set; }
    public string? Query { get; set; }
    public List<Commande> Commandes { get; set; } = new();
}

public record LivreVendu(string Titre, int Quantite);
public record RevenuMensuel(string Mois, decimal Montant);

public class StatistiquesViewModel
{
    public decimal RevenusDuMois { get; set; }
    public int CommandesDuMois { get; set; }
    public int ARetirer { get; set; }
    public int Utilisateurs { get; set; }
    public List<LivreVendu> MeilleuresVentes { get; set; } = new();
    public List<RevenuMensuel> Revenus { get; set; } = new();
}

public static class AffichageAchats
{
    public static string Dt(decimal montant) => montant.ToString("0.000") + " DT";

    public static string Libelle(FormatLivre f) => f == FormatLivre.Papier ? "Papier" : "Numérique";

    public static string Libelle(StatutCommande s) => s switch
    {
        StatutCommande.Payee => "Payée",
        StatutCommande.PreteARetirer => "Prête à retirer",
        StatutCommande.Remise => "Remise au client",
        StatutCommande.Annulee => "Annulée",
        _ => "Remboursée"
    };

    public static string Badge(StatutCommande s) => s switch
    {
        StatutCommande.Payee => "text-bg-primary",
        StatutCommande.PreteARetirer => "text-bg-warning",
        StatutCommande.Remise => "text-bg-success",
        _ => "text-bg-secondary"
    };
}
