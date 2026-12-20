namespace Librairie.Domain.Entities;

// Module Catalogue (Sharaf) : auteurs, catégories, livres, exemplaires physiques, avis.

/// <summary>État physique d'un exemplaire papier. HorsService = ne peut plus être loué.</summary>
public enum EtatExemplaire { Bon, Abime, HorsService }

public class Auteur
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Biographie { get; set; }
    public List<Livre> Livres { get; set; } = new();
}

public class Categorie
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<Livre> Livres { get; set; } = new();
}

/// <summary>
/// Un titre du catalogue. Il peut exister en papier (vente et/ou location d'exemplaires)
/// et/ou en numérique (vente et/ou location, avec un fichier PDF lisible en ligne).
/// </summary>
public class Livre
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string? Isbn { get; set; }
    public string? Description { get; set; }
    public string? Editeur { get; set; }
    public int? AnneePublication { get; set; }
    public string Langue { get; set; } = "Français";
    public int? NbPages { get; set; }

    /// <summary>Nom du fichier de couverture dans wwwroot/uploads/couvertures (null = couverture par défaut).</summary>
    public string? Couverture { get; set; }

    public int AuteurId { get; set; }
    public Auteur? Auteur { get; set; }
    public int CategorieId { get; set; }
    public Categorie? Categorie { get; set; }

    /// <summary>Prix de vente du livre papier en TND (null = non vendu en papier).</summary>
    public decimal? PrixPapier { get; set; }
    /// <summary>Prix de vente du livre numérique en TND (null = non vendu en numérique).</summary>
    public decimal? PrixNumerique { get; set; }

    /// <summary>Nom du fichier PDF dans App_Data/numerique (jamais dans wwwroot : contenu protégé).</summary>
    public string? FichierNumerique { get; set; }
    /// <summary>Le numérique peut-il être loué (accès temporaire) ?</summary>
    public bool LouableNumerique { get; set; } = true;

    /// <summary>false = livre archivé : il disparaît du catalogue public mais l'historique reste.</summary>
    public bool EstActif { get; set; } = true;
    public DateTime DateAjout { get; set; } = DateTime.UtcNow;

    public List<Exemplaire> Exemplaires { get; set; } = new();
    public List<Avis> Avis { get; set; } = new();
}

/// <summary>Un exemplaire papier physique d'un livre (stock louable).</summary>
public class Exemplaire
{
    public int Id { get; set; }
    public int LivreId { get; set; }
    public Livre? Livre { get; set; }
    /// <summary>Code unique inscrit sur l'exemplaire, ex. LIV-0001-02.</summary>
    public string Code { get; set; } = string.Empty;
    public EtatExemplaire Etat { get; set; } = EtatExemplaire.Bon;
    public DateTime DateAjout { get; set; } = DateTime.UtcNow;
}

/// <summary>Avis d'un client sur un livre : une note de 1 à 5 et un commentaire. Un seul avis par client et par livre.</summary>
public class Avis
{
    public int Id { get; set; }
    public int LivreId { get; set; }
    public Livre? Livre { get; set; }
    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser? Utilisateur { get; set; }
    public int Note { get; set; }
    public string? Commentaire { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
}
