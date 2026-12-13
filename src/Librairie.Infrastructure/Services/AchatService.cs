using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Infrastructure.Services;

public class AchatService : IAchatService
{
    private const int QuantiteMax = 10;

    private readonly AppDbContext _db;
    private readonly ICatalogueService _catalogue;

    public AchatService(AppDbContext db, ICatalogueService catalogue)
    {
        _db = db;
        _catalogue = catalogue;
    }

    public async Task<List<ArticlePanier>> PanierAsync(string userId)
    {
        var lignes = await _db.LignesPanier.Where(l => l.UtilisateurId == userId).OrderBy(l => l.Id).ToListAsync();

        var panier = new List<ArticlePanier>();
        foreach (var l in lignes)
        {
            var article = await _catalogue.TrouverAsync(l.LivreId, l.Format);
            if (article is not null)
                panier.Add(new ArticlePanier(l.Id, article, l.Quantite));
        }
        return panier;
    }

    public async Task<Resultat> AjouterAsync(string userId, int livreId, FormatLivre format)
    {
        var article = await _catalogue.TrouverAsync(livreId, format);
        if (article is null) return Resultat.Echec("Ce livre n'est pas disponible.");

        if (format == FormatLivre.Numerique && await PossedeAsync(userId, livreId))
            return Resultat.Echec("Ce livre numérique est déjà dans votre bibliothèque.");

        var ligne = await _db.LignesPanier.FirstOrDefaultAsync(
            l => l.UtilisateurId == userId && l.LivreId == livreId && l.Format == format);

        if (ligne is null)
            _db.LignesPanier.Add(new LignePanier { UtilisateurId = userId, LivreId = livreId, Format = format });
        else if (format == FormatLivre.Numerique)
            return Resultat.Echec("Ce livre numérique est déjà dans votre panier.");
        else
            ligne.Quantite = Math.Min(ligne.Quantite + 1, QuantiteMax);

        await _db.SaveChangesAsync();
        return Resultat.Ok($"« {article.Titre} » ajouté au panier.");
    }

    public async Task ModifierQuantiteAsync(string userId, int ligneId, int quantite)
    {
        var ligne = await _db.LignesPanier.FirstOrDefaultAsync(l => l.Id == ligneId && l.UtilisateurId == userId);
        if (ligne is null) return;

        if (quantite <= 0)
            _db.LignesPanier.Remove(ligne);
        else
            ligne.Quantite = ligne.Format == FormatLivre.Numerique ? 1 : Math.Min(quantite, QuantiteMax);

        await _db.SaveChangesAsync();
    }

    public async Task<Resultat> PayerAsync(string userId, decimal totalAffiche)
    {
        var panier = await PanierAsync(userId);
        if (panier.Count == 0) return Resultat.Echec("Votre panier est vide.");

        var total = panier.Sum(a => a.SousTotal);
        if (total != totalAffiche)
            return Resultat.Echec("Votre panier a changé. Vérifiez le total puis validez à nouveau.");

        foreach (var a in panier.Where(a => a.Article.Format == FormatLivre.Numerique))
            if (await PossedeAsync(userId, a.Article.LivreId))
                return Resultat.Echec($"« {a.Article.Titre} » est déjà dans votre bibliothèque. Retirez-le du panier.");

        var commande = new Commande
        {
            UtilisateurId = userId,
            Total = total,
            Lignes = panier.Select(a => new LigneCommande
            {
                LivreId = a.Article.LivreId,
                Titre = a.Article.Titre,
                Format = a.Article.Format,
                PrixUnitaire = a.Article.Prix,
                Quantite = a.Quantite
            }).ToList()
        };

        _db.Commandes.Add(commande);
        _db.LignesPanier.RemoveRange(await _db.LignesPanier.Where(l => l.UtilisateurId == userId).ToListAsync());

        try
        {
            // Une seule transaction : commande créée ET panier vidé.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Double clic : le panier a déjà été vidé par la première requête.
            return Resultat.Echec("Cette commande a déjà été traitée. Consultez « Mes commandes ».");
        }

        return Resultat.Ok("Paiement accepté.", commande.Id);
    }

    public Task<List<Commande>> CommandesAsync(string userId) =>
        _db.Commandes.AsNoTracking().Include(c => c.Lignes)
            .Where(c => c.UtilisateurId == userId)
            .OrderByDescending(c => c.DateCommande)
            .ToListAsync();

    public Task<Commande?> CommandeAsync(int id, string? userId) =>
        _db.Commandes.AsNoTracking().Include(c => c.Lignes).Include(c => c.Utilisateur)
            .FirstOrDefaultAsync(c => c.Id == id && (userId == null || c.UtilisateurId == userId));

    public Task<List<LigneCommande>> BibliothequeAsync(string userId) =>
        _db.LignesCommande.AsNoTracking().Include(l => l.Commande)
            .Where(l => l.Format == FormatLivre.Numerique
                        && l.Commande!.UtilisateurId == userId
                        && l.Commande.Statut != StatutCommande.Annulee
                        && l.Commande.Statut != StatutCommande.Remboursee)
            .OrderBy(l => l.Titre)
            .ToListAsync();

    public Task<List<Commande>> RechercherAsync(StatutCommande? statut, string? q)
    {
        var query = _db.Commandes.AsNoTracking().Include(c => c.Lignes).Include(c => c.Utilisateur).AsQueryable();

        if (statut is not null)
            query = query.Where(c => c.Statut == statut);

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(c => c.Utilisateur!.Email!.Contains(q)
                                     || c.Utilisateur.FirstName.Contains(q)
                                     || c.Utilisateur.LastName.Contains(q));
        }

        return query.OrderByDescending(c => c.DateCommande).Take(200).ToListAsync();
    }

    public async Task<Resultat> ChangerStatutAsync(int id, StatutCommande nouveau)
    {
        var commande = await _db.Commandes.Include(c => c.Lignes).FirstOrDefaultAsync(c => c.Id == id);
        if (commande is null) return Resultat.Echec("Commande introuvable.");

        if (!TransitionsCommande.Possibles(commande).Contains(nouveau))
            return Resultat.Echec("Ce changement de statut n'est pas autorisé.");

        commande.Statut = nouveau;
        await _db.SaveChangesAsync();
        return Resultat.Ok($"Commande n° {commande.Id} mise à jour.");
    }

    private Task<bool> PossedeAsync(string userId, int livreId) =>
        _db.LignesCommande.AnyAsync(l => l.LivreId == livreId
                                         && l.Format == FormatLivre.Numerique
                                         && l.Commande!.UtilisateurId == userId
                                         && l.Commande.Statut != StatutCommande.Annulee
                                         && l.Commande.Statut != StatutCommande.Remboursee);
}
