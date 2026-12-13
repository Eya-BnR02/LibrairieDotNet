namespace Librairie.Domain.Entities;

public enum FormatLivre { Papier, Numerique }

public enum StatutCommande { Payee, PreteARetirer, Remise, Annulee, Remboursee }

/// <summary>Ligne du panier d'un client. Le prix n'est pas stocké : il vient toujours du catalogue.</summary>
public class LignePanier
{
    public int Id { get; set; }
    public string UtilisateurId { get; set; } = string.Empty;
    public int LivreId { get; set; }
    public FormatLivre Format { get; set; }
    public int Quantite { get; set; } = 1;
}

public class Commande
{
    public int Id { get; set; }
    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser? Utilisateur { get; set; }
    public DateTime DateCommande { get; set; } = DateTime.UtcNow;
    public StatutCommande Statut { get; set; } = StatutCommande.Payee;
    public decimal Total { get; set; }
    public List<LigneCommande> Lignes { get; set; } = new();

    public bool ContientPapier => Lignes.Any(l => l.Format == FormatLivre.Papier);
    public bool EstActive => Statut is not (StatutCommande.Annulee or StatutCommande.Remboursee);
}

/// <summary>Copie du titre et du prix au moment de l'achat : la facture ne change jamais.</summary>
public class LigneCommande
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public Commande? Commande { get; set; }
    public int LivreId { get; set; }
    public string Titre { get; set; } = string.Empty;
    public FormatLivre Format { get; set; }
    public decimal PrixUnitaire { get; set; }
    public int Quantite { get; set; }

    public decimal SousTotal => PrixUnitaire * Quantite;
}
