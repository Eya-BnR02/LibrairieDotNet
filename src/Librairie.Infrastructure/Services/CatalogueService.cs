using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Infrastructure.Services;

/// <summary>
/// Catalogue réel du module Catalogue : il alimente les achats et les locations.
/// Une seule classe, deux contrats : ICatalogueService (prix de vente) et ICatalogueLocation (stock louable).
/// </summary>
public class CatalogueService : ICatalogueService, ICatalogueLocation
{
    private readonly AppDbContext _db;

    public CatalogueService(AppDbContext db) => _db = db;

    // Données minimales lues en base ; les deux contrats en tirent leurs articles.
    private record Ligne(int Id, string Titre, string Auteur, decimal? PrixPapier, decimal? PrixNumerique,
        bool AFichier, bool LouableNumerique, int Louables, int TotalExemplaires);

    private IQueryable<Ligne> Lignes(int? livreId = null)
    {
        var q = _db.Livres.AsNoTracking().Where(l => l.EstActif);
        if (livreId is int id) q = q.Where(l => l.Id == id);
        // Tri AVANT la projection : EF Core ne sait pas toujours trier sur les membres d'un record construit par constructeur.
        return q.OrderBy(l => l.Titre).Select(l => new Ligne(l.Id, l.Titre, l.Auteur!.Nom, l.PrixPapier, l.PrixNumerique,
            l.FichierNumerique != null, l.LouableNumerique,
            l.Exemplaires.Count(e => e.Etat != EtatExemplaire.HorsService), l.Exemplaires.Count()));
    }

    // ---------------------------------------------------------------- Achats
    private static IEnumerable<ArticleCatalogue> VersVente(Ligne l)
    {
        if (l.PrixPapier is decimal p)
            yield return new ArticleCatalogue(l.Id, l.Titre, l.Auteur, FormatLivre.Papier, p);
        // Un numérique sans fichier ne peut pas être lu : on ne le vend pas.
        if (l.PrixNumerique is decimal n && l.AFichier)
            yield return new ArticleCatalogue(l.Id, l.Titre, l.Auteur, FormatLivre.Numerique, n);
    }

    async Task<IReadOnlyList<ArticleCatalogue>> ICatalogueService.ListerAsync() =>
        (await Lignes().ToListAsync()).SelectMany(VersVente).ToList();

    async Task<ArticleCatalogue?> ICatalogueService.TrouverAsync(int livreId, FormatLivre format)
    {
        var l = await Lignes(livreId).FirstOrDefaultAsync();
        return l is null ? null : VersVente(l).FirstOrDefault(a => a.Format == format);
    }

    // ------------------------------------------------------------- Locations
    private static IEnumerable<ArticleLocation> VersLocation(Ligne l)
    {
        // Papier : louable dès que le livre possède des exemplaires (même 0 disponible : « Me prévenir »).
        if (l.TotalExemplaires > 0)
            yield return new ArticleLocation(l.Id, l.Titre, l.Auteur, FormatLivre.Papier, l.Louables);
        if (l.LouableNumerique && l.AFichier)
            yield return new ArticleLocation(l.Id, l.Titre, l.Auteur, FormatLivre.Numerique, 0);
    }

    async Task<IReadOnlyList<ArticleLocation>> ICatalogueLocation.ListerAsync() =>
        (await Lignes().ToListAsync()).SelectMany(VersLocation).ToList();

    async Task<ArticleLocation?> ICatalogueLocation.TrouverAsync(int livreId, FormatLivre format)
    {
        var l = await Lignes(livreId).FirstOrDefaultAsync();
        return l is null ? null : VersLocation(l).FirstOrDefault(a => a.Format == format);
    }
}
