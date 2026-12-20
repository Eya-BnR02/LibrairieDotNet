using Librairie.Domain.Entities;

namespace Librairie.Application.Interfaces;

/// <summary>Ligne de la liste du catalogue (public ou admin).</summary>
public record LivreResume(int Id, string Titre, string Auteur, int AuteurId, string Categorie, int CategorieId,
    string? Couverture, decimal? PrixPapier, decimal? PrixNumerique, bool LouablePapier, bool LouableNumerique,
    double? NoteMoyenne, int NbAvis, int NbExemplaires, bool EstActif)
{
    public bool VenduPapier => PrixPapier is not null;
    public bool VenduNumerique => PrixNumerique is not null;
}

public record RechercheLivres(string? Q = null, int? CategorieId = null, int? AuteurId = null,
    FormatLivre? Format = null, string? Tri = null, int Page = 1, int TaillePage = 12);

public record PageLivres(List<LivreResume> Livres, int Page, int TotalPages, int Total);

public record ResumeAvis(double? Moyenne, int Total, int[] Repartition);

/// <summary>Un livre numérique que le client peut lire : acheté (accès permanent) ou loué (jusqu'à l'échéance).</summary>
public record LectureNumerique(Livre Livre, bool Achete, DateTime? Echeance);

/// <summary>Gestion du catalogue : livres, auteurs, catégories, exemplaires et avis. EN: catalogue management.</summary>
public interface ICatalogueGestion
{
    // ----- Livres -----
    Task<PageLivres> RechercherLivresAsync(RechercheLivres r, bool inclureArchives = false);
    Task<Livre?> TrouverLivreAsync(int id);
    Task<Resultat> EnregistrerLivreAsync(Livre livre);
    Task<Resultat> ChangerActifAsync(int id, bool actif);

    // ----- Auteurs -----
    Task<List<Auteur>> ListerAuteursAsync();
    Task<Auteur?> TrouverAuteurAsync(int id);
    Task<Resultat> EnregistrerAuteurAsync(Auteur auteur);
    Task<Resultat> SupprimerAuteurAsync(int id);

    // ----- Catégories -----
    Task<List<Categorie>> ListerCategoriesAsync();
    Task<Categorie?> TrouverCategorieAsync(int id);
    Task<Resultat> EnregistrerCategorieAsync(Categorie categorie);
    Task<Resultat> SupprimerCategorieAsync(int id);

    // ----- Exemplaires -----
    Task<List<Exemplaire>> ListerExemplairesAsync(int livreId);
    Task<Resultat> AjouterExemplairesAsync(int livreId, int nombre);
    Task<Resultat> ChangerEtatExemplaireAsync(int id, EtatExemplaire etat);
    Task<Resultat> SupprimerExemplaireAsync(int id);

    // ----- Avis -----
    Task<List<Avis>> AvisDuLivreAsync(int livreId);
    Task<ResumeAvis> ResumeAvisAsync(int livreId);
    Task<Avis?> MonAvisAsync(int livreId, string userId);
    Task<Resultat> PeutDonnerAvisAsync(int livreId, string userId);
    Task<Resultat> DonnerAvisAsync(int livreId, string userId, int note, string? commentaire);
    /// <summary>userId null = suppression par le personnel (modération).</summary>
    Task<Resultat> SupprimerAvisAsync(int id, string? userId);
    Task<List<Avis>> DerniersAvisAsync(int max = 100);

    // ----- Numérique -----
    /// <summary>Le client possède-t-il ce livre numérique (achat) ou le loue-t-il encore (location valide) ?</summary>
    Task<bool> PeutLireAsync(string userId, int livreId);
    /// <summary>Livres numériques lisibles par ce client (achetés + loués en cours).</summary>
    Task<List<LectureNumerique>> MesLecturesAsync(string userId);
}
