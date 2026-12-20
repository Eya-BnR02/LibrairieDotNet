using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Librairie.Web.ViewModels;

// ---------------------------------------------------------------- Public
public class CatalogueIndexViewModel
{
    public RechercheLivres Recherche { get; set; } = new();
    public PageLivres Page { get; set; } = new(new(), 1, 1, 0);
    public List<Categorie> Categories { get; set; } = new();
    public List<Auteur> Auteurs { get; set; } = new();
}

public class LivreDetailsViewModel
{
    public Livre Livre { get; set; } = new();
    public ResumeAvis Resume { get; set; } = new(null, 0, new int[5]);
    public List<Avis> Avis { get; set; } = new();
    public Avis? MonAvis { get; set; }
    public bool Connecte { get; set; }
    public bool EstClient { get; set; }
    public bool PeutLire { get; set; }
    public bool PeutDonnerAvis { get; set; }
    public string? RaisonAvis { get; set; }
    public int NbExemplairesLouables { get; set; }
}

// ----------------------------------------------------------------- Admin
public class LivresAdminViewModel
{
    public RechercheLivres Recherche { get; set; } = new();
    public PageLivres Page { get; set; } = new(new(), 1, 1, 0);
    public List<Categorie> Categories { get; set; } = new();
}

public class LivreFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200, ErrorMessage = "200 caractères maximum.")]
    public string Titre { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "20 caractères maximum.")]
    public string? Isbn { get; set; }

    [StringLength(4000, ErrorMessage = "4000 caractères maximum.")]
    public string? Description { get; set; }

    [StringLength(120, ErrorMessage = "120 caractères maximum.")]
    public string? Editeur { get; set; }

    [Range(1000, 2100, ErrorMessage = "Année invalide.")]
    public int? AnneePublication { get; set; }

    [Required(ErrorMessage = "La langue est obligatoire.")]
    [StringLength(40, ErrorMessage = "40 caractères maximum.")]
    public string Langue { get; set; } = "Français";

    [Range(1, 100000, ErrorMessage = "Nombre de pages invalide.")]
    public int? NbPages { get; set; }

    [Required(ErrorMessage = "Choisissez un auteur.")]
    public int? AuteurId { get; set; }

    [Required(ErrorMessage = "Choisissez une catégorie.")]
    public int? CategorieId { get; set; }

    // Prix saisis en texte : on accepte « 24.5 » et « 24,5 » quelle que soit la culture du serveur.
    public string? PrixPapier { get; set; }
    public string? PrixNumerique { get; set; }

    public bool LouableNumerique { get; set; } = true;

    public IFormFile? FichierCouverture { get; set; }
    public IFormFile? FichierPdf { get; set; }
    public bool SupprimerCouverture { get; set; }
    public bool SupprimerPdf { get; set; }

    public string? CouvertureActuelle { get; set; }
    public string? PdfActuel { get; set; }

    public List<SelectListItem> Auteurs { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();

    public static bool TryPrix(string? texte, out decimal? prix)
    {
        prix = null;
        if (string.IsNullOrWhiteSpace(texte)) return true;
        var ok = decimal.TryParse(texte.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v);
        if (!ok || v < 0 || v > 1_000_000) return false;
        prix = v;
        return true;
    }

    public static string? FormaterPrix(decimal? prix) => prix?.ToString("0.000", CultureInfo.InvariantCulture);
}

public class ExemplairesViewModel
{
    public Livre Livre { get; set; } = new();
    public List<Exemplaire> Exemplaires { get; set; } = new();
}

public class AuteurFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(120, ErrorMessage = "120 caractères maximum.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "2000 caractères maximum.")]
    public string? Biographie { get; set; }
}

public class CategorieFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80, ErrorMessage = "80 caractères maximum.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "500 caractères maximum.")]
    public string? Description { get; set; }
}

// ------------------------------------------------------------- Affichage
public static class AffichageCatalogue
{
    public static string Libelle(EtatExemplaire e) => e switch
    {
        EtatExemplaire.Bon => "Bon état",
        EtatExemplaire.Abime => "Abîmé",
        _ => "Hors service"
    };

    public static string Badge(EtatExemplaire e) => e switch
    {
        EtatExemplaire.Bon => "ok",
        EtatExemplaire.Abime => "gold",
        _ => "bad"
    };

    public static string Note(double? moyenne) => moyenne is double m ? m.ToString("0.0", CultureInfo.InvariantCulture) : "–";

    public static string DateFr(DateTime utc) => utc.ToLocalTime().ToString("dd/MM/yyyy");
}
