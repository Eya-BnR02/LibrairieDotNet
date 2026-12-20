using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Infrastructure.Services;

/// <summary>Règles métier du module Catalogue. EN: catalogue business rules.</summary>
public class CatalogueGestionService : ICatalogueGestion
{
    /// <summary>Seuls les clients qui ont acheté ou loué le livre peuvent le noter (avis vérifiés).</summary>
    public const bool AvisReserveAuxClients = true;
    public const int MaxExemplairesParAjout = 50;

    private readonly AppDbContext _db;
    private readonly ILocationService _locations;

    public CatalogueGestionService(AppDbContext db, ILocationService locations)
    {
        _db = db;
        _locations = locations;
    }

    private async Task<Resultat> EnregistrerAsync(string message)
    {
        try
        {
            await _db.SaveChangesAsync();
            return Resultat.Ok(message);
        }
        catch (DbUpdateException)
        {
            return Resultat.Echec("Enregistrement impossible (valeur déjà utilisée ou donnée liée). Réessayez.");
        }
    }

    // =====================================================================
    // LIVRES
    // =====================================================================

    public async Task<PageLivres> RechercherLivresAsync(RechercheLivres r, bool inclureArchives = false)
    {
        var q = _db.Livres.AsNoTracking().AsQueryable();
        if (!inclureArchives) q = q.Where(l => l.EstActif);

        if (!string.IsNullOrWhiteSpace(r.Q))
        {
            var t = r.Q.Trim();
            q = q.Where(l => l.Titre.Contains(t) || l.Auteur!.Nom.Contains(t) || (l.Isbn != null && l.Isbn.Contains(t)));
        }
        if (r.CategorieId is int c) q = q.Where(l => l.CategorieId == c);
        if (r.AuteurId is int a) q = q.Where(l => l.AuteurId == a);
        if (r.Format == FormatLivre.Papier)
            q = q.Where(l => l.PrixPapier != null || l.Exemplaires.Any(e => e.Etat != EtatExemplaire.HorsService));
        else if (r.Format == FormatLivre.Numerique)
            q = q.Where(l => l.FichierNumerique != null && (l.PrixNumerique != null || l.LouableNumerique));

        var total = await q.CountAsync();
        var taille = Math.Clamp(r.TaillePage, 1, 60);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        var page = Math.Clamp(r.Page, 1, pages);

        q = r.Tri switch
        {
            "titre" => q.OrderBy(l => l.Titre),
            "prix" => q.OrderBy(l => l.PrixPapier ?? l.PrixNumerique ?? decimal.MaxValue).ThenBy(l => l.Titre),
            "note" => q.OrderByDescending(l => l.Avis.Average(x => (double?)x.Note) ?? 0).ThenBy(l => l.Titre),
            _ => q.OrderByDescending(l => l.DateAjout).ThenBy(l => l.Titre)
        };

        var livres = await q.Skip((page - 1) * taille).Take(taille)
            .Select(l => new LivreResume(l.Id, l.Titre, l.Auteur!.Nom, l.AuteurId, l.Categorie!.Nom, l.CategorieId,
                l.Couverture, l.PrixPapier, l.PrixNumerique,
                l.Exemplaires.Any(e => e.Etat != EtatExemplaire.HorsService),
                l.LouableNumerique && l.FichierNumerique != null,
                l.Avis.Average(x => (double?)x.Note), l.Avis.Count(),
                l.Exemplaires.Count(), l.EstActif))
            .ToListAsync();

        return new PageLivres(livres, page, pages, total);
    }

    public Task<Livre?> TrouverLivreAsync(int id) =>
        _db.Livres.AsNoTracking().Include(l => l.Auteur).Include(l => l.Categorie).Include(l => l.Exemplaires)
            .FirstOrDefaultAsync(l => l.Id == id);

    public async Task<Resultat> EnregistrerLivreAsync(Livre livre)
    {
        livre.Titre = livre.Titre?.Trim() ?? string.Empty;
        if (livre.Titre.Length == 0) return Resultat.Echec("Le titre est obligatoire.");
        if (livre.PrixPapier < 0 || livre.PrixNumerique < 0) return Resultat.Echec("Un prix ne peut pas être négatif.");
        if (livre.AnneePublication is < 1000 or > 2100) return Resultat.Echec("Année de publication invalide.");
        if (livre.NbPages is < 1) return Resultat.Echec("Nombre de pages invalide.");
        if (!await _db.Auteurs.AnyAsync(a => a.Id == livre.AuteurId)) return Resultat.Echec("Auteur introuvable.");
        if (!await _db.Categories.AnyAsync(c => c.Id == livre.CategorieId)) return Resultat.Echec("Catégorie introuvable.");

        livre.Isbn = string.IsNullOrWhiteSpace(livre.Isbn) ? null : livre.Isbn.Trim();
        if (livre.Isbn is not null && await _db.Livres.AnyAsync(l => l.Isbn == livre.Isbn && l.Id != livre.Id))
            return Resultat.Echec("Un autre livre porte déjà cet ISBN.");

        if (livre.Id == 0)
        {
            _db.Livres.Add(livre);
            return await EnregistrerAsync($"Livre « {livre.Titre} » ajouté.");
        }

        var existant = await _db.Livres.FirstOrDefaultAsync(l => l.Id == livre.Id);
        if (existant is null) return Resultat.Echec("Livre introuvable.");

        existant.Titre = livre.Titre;
        existant.Isbn = livre.Isbn;
        existant.Description = livre.Description;
        existant.Editeur = livre.Editeur;
        existant.AnneePublication = livre.AnneePublication;
        existant.Langue = livre.Langue;
        existant.NbPages = livre.NbPages;
        existant.Couverture = livre.Couverture;
        existant.AuteurId = livre.AuteurId;
        existant.CategorieId = livre.CategorieId;
        existant.PrixPapier = livre.PrixPapier;
        existant.PrixNumerique = livre.PrixNumerique;
        existant.FichierNumerique = livre.FichierNumerique;
        existant.LouableNumerique = livre.LouableNumerique;
        return await EnregistrerAsync($"Livre « {existant.Titre} » mis à jour.");
    }

    public async Task<Resultat> ChangerActifAsync(int id, bool actif)
    {
        var l = await _db.Livres.FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return Resultat.Echec("Livre introuvable.");
        l.EstActif = actif;
        return await EnregistrerAsync(actif ? $"« {l.Titre} » est de nouveau au catalogue."
                                            : $"« {l.Titre} » est archivé (retiré du catalogue public).");
    }

    // =====================================================================
    // AUTEURS
    // =====================================================================

    public Task<List<Auteur>> ListerAuteursAsync() =>
        _db.Auteurs.AsNoTracking().Include(a => a.Livres).OrderBy(a => a.Nom).ToListAsync();

    public Task<Auteur?> TrouverAuteurAsync(int id) => _db.Auteurs.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);

    public async Task<Resultat> EnregistrerAuteurAsync(Auteur auteur)
    {
        auteur.Nom = auteur.Nom?.Trim() ?? string.Empty;
        if (auteur.Nom.Length == 0) return Resultat.Echec("Le nom de l'auteur est obligatoire.");

        if (auteur.Id == 0)
        {
            _db.Auteurs.Add(auteur);
            return await EnregistrerAsync($"Auteur « {auteur.Nom} » ajouté.");
        }
        var existant = await _db.Auteurs.FirstOrDefaultAsync(a => a.Id == auteur.Id);
        if (existant is null) return Resultat.Echec("Auteur introuvable.");
        existant.Nom = auteur.Nom;
        existant.Biographie = auteur.Biographie;
        return await EnregistrerAsync($"Auteur « {existant.Nom} » mis à jour.");
    }

    public async Task<Resultat> SupprimerAuteurAsync(int id)
    {
        var a = await _db.Auteurs.FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return Resultat.Echec("Auteur introuvable.");
        if (await _db.Livres.AnyAsync(l => l.AuteurId == id))
            return Resultat.Echec("Impossible : cet auteur a encore des livres au catalogue.");
        _db.Auteurs.Remove(a);
        return await EnregistrerAsync($"Auteur « {a.Nom} » supprimé.");
    }

    // =====================================================================
    // CATÉGORIES
    // =====================================================================

    public Task<List<Categorie>> ListerCategoriesAsync() =>
        _db.Categories.AsNoTracking().Include(c => c.Livres).OrderBy(c => c.Nom).ToListAsync();

    public Task<Categorie?> TrouverCategorieAsync(int id) => _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

    public async Task<Resultat> EnregistrerCategorieAsync(Categorie categorie)
    {
        categorie.Nom = categorie.Nom?.Trim() ?? string.Empty;
        if (categorie.Nom.Length == 0) return Resultat.Echec("Le nom de la catégorie est obligatoire.");
        if (await _db.Categories.AnyAsync(c => c.Nom == categorie.Nom && c.Id != categorie.Id))
            return Resultat.Echec("Cette catégorie existe déjà.");

        if (categorie.Id == 0)
        {
            _db.Categories.Add(categorie);
            return await EnregistrerAsync($"Catégorie « {categorie.Nom} » ajoutée.");
        }
        var existante = await _db.Categories.FirstOrDefaultAsync(c => c.Id == categorie.Id);
        if (existante is null) return Resultat.Echec("Catégorie introuvable.");
        existante.Nom = categorie.Nom;
        existante.Description = categorie.Description;
        return await EnregistrerAsync($"Catégorie « {existante.Nom} » mise à jour.");
    }

    public async Task<Resultat> SupprimerCategorieAsync(int id)
    {
        var c = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return Resultat.Echec("Catégorie introuvable.");
        if (await _db.Livres.AnyAsync(l => l.CategorieId == id))
            return Resultat.Echec("Impossible : cette catégorie contient encore des livres.");
        _db.Categories.Remove(c);
        return await EnregistrerAsync($"Catégorie « {c.Nom} » supprimée.");
    }

    // =====================================================================
    // EXEMPLAIRES
    // =====================================================================

    public Task<List<Exemplaire>> ListerExemplairesAsync(int livreId) =>
        _db.Exemplaires.AsNoTracking().Where(e => e.LivreId == livreId).OrderBy(e => e.Code).ToListAsync();

    public async Task<Resultat> AjouterExemplairesAsync(int livreId, int nombre)
    {
        if (nombre < 1 || nombre > MaxExemplairesParAjout)
            return Resultat.Echec($"Ajoutez entre 1 et {MaxExemplairesParAjout} exemplaires à la fois.");
        if (!await _db.Livres.AnyAsync(l => l.Id == livreId)) return Resultat.Echec("Livre introuvable.");

        // Numéro suivant = plus grand numéro déjà utilisé + 1 (les suppressions ne créent pas de doublons).
        var codes = await _db.Exemplaires.Where(e => e.LivreId == livreId).Select(e => e.Code).ToListAsync();
        var dernier = codes
            .Select(c => int.TryParse(c[(c.LastIndexOf('-') + 1)..], out var n) ? n : 0)
            .DefaultIfEmpty(0).Max();

        for (var i = 1; i <= nombre; i++)
            _db.Exemplaires.Add(new Exemplaire { LivreId = livreId, Code = $"LIV-{livreId:D4}-{dernier + i:D2}" });

        return await EnregistrerAsync($"{nombre} exemplaire(s) ajouté(s).");
    }

    // On ne peut pas retirer un exemplaire si tous les exemplaires restants sont déjà prêtés.
    private async Task<bool> RetraitPossibleAsync(Exemplaire e)
    {
        if (e.Etat == EtatExemplaire.HorsService) return true;
        var louables = await _db.Exemplaires.CountAsync(x => x.LivreId == e.LivreId && x.Etat != EtatExemplaire.HorsService);
        var enCours = await _db.Locations.CountAsync(l => l.LivreId == e.LivreId && l.Format == FormatLivre.Papier
            && l.Statut != StatutLocation.Retournee && l.Statut != StatutLocation.Annulee);
        return louables - 1 >= enCours;
    }

    public async Task<Resultat> ChangerEtatExemplaireAsync(int id, EtatExemplaire etat)
    {
        var e = await _db.Exemplaires.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return Resultat.Echec("Exemplaire introuvable.");
        if (e.Etat == etat) return Resultat.Ok("Aucun changement.");

        if (etat == EtatExemplaire.HorsService && !await RetraitPossibleAsync(e))
            return Resultat.Echec("Impossible : tous les exemplaires restants sont déjà loués ou réservés.");

        e.Etat = etat;
        return await EnregistrerAsync($"Exemplaire {e.Code} : état mis à jour.");
    }

    public async Task<Resultat> SupprimerExemplaireAsync(int id)
    {
        var e = await _db.Exemplaires.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return Resultat.Echec("Exemplaire introuvable.");
        if (!await RetraitPossibleAsync(e))
            return Resultat.Echec("Impossible : tous les exemplaires restants sont déjà loués ou réservés.");
        _db.Exemplaires.Remove(e);
        return await EnregistrerAsync($"Exemplaire {e.Code} supprimé.");
    }

    // =====================================================================
    // AVIS
    // =====================================================================

    public Task<List<Avis>> AvisDuLivreAsync(int livreId) =>
        _db.Avis.AsNoTracking().Include(a => a.Utilisateur).Where(a => a.LivreId == livreId)
            .OrderByDescending(a => a.Date).ToListAsync();

    public async Task<ResumeAvis> ResumeAvisAsync(int livreId)
    {
        var notes = await _db.Avis.AsNoTracking().Where(a => a.LivreId == livreId).Select(a => a.Note).ToListAsync();
        var repartition = new int[5];
        foreach (var n in notes) repartition[Math.Clamp(n, 1, 5) - 1]++;
        return new ResumeAvis(notes.Count == 0 ? null : notes.Average(), notes.Count, repartition);
    }

    public Task<Avis?> MonAvisAsync(int livreId, string userId) =>
        _db.Avis.AsNoTracking().FirstOrDefaultAsync(a => a.LivreId == livreId && a.UtilisateurId == userId);

    public async Task<Resultat> PeutDonnerAvisAsync(int livreId, string userId)
    {
        if (!await _db.Livres.AnyAsync(l => l.Id == livreId && l.EstActif)) return Resultat.Echec("Livre introuvable.");
        if (!AvisReserveAuxClients) return Resultat.Ok("Vous pouvez donner votre avis.");

        var achete = await _db.LignesCommande.AnyAsync(l => l.LivreId == livreId
            && l.Commande!.UtilisateurId == userId
            && l.Commande.Statut != StatutCommande.Annulee && l.Commande.Statut != StatutCommande.Remboursee);
        var loue = await _db.Locations.AnyAsync(l => l.LivreId == livreId && l.UtilisateurId == userId
            && l.Statut != StatutLocation.Annulee);

        return achete || loue
            ? Resultat.Ok("Vous pouvez donner votre avis.")
            : Resultat.Echec("Seuls les clients ayant acheté ou loué ce livre peuvent donner leur avis.");
    }

    public async Task<Resultat> DonnerAvisAsync(int livreId, string userId, int note, string? commentaire)
    {
        if (note is < 1 or > 5) return Resultat.Echec("La note doit être comprise entre 1 et 5.");
        commentaire = string.IsNullOrWhiteSpace(commentaire) ? null : commentaire.Trim();
        if (commentaire is { Length: > 1000 }) return Resultat.Echec("Le commentaire est limité à 1000 caractères.");

        var droit = await PeutDonnerAvisAsync(livreId, userId);
        if (!droit.Succes) return droit;

        var avis = await _db.Avis.FirstOrDefaultAsync(a => a.LivreId == livreId && a.UtilisateurId == userId);
        if (avis is null)
        {
            _db.Avis.Add(new Avis { LivreId = livreId, UtilisateurId = userId, Note = note, Commentaire = commentaire });
            return await EnregistrerAsync("Merci, votre avis est publié.");
        }
        avis.Note = note;
        avis.Commentaire = commentaire;
        avis.Date = DateTime.UtcNow;
        return await EnregistrerAsync("Votre avis a été mis à jour.");
    }

    public async Task<Resultat> SupprimerAvisAsync(int id, string? userId)
    {
        var a = await _db.Avis.FirstOrDefaultAsync(x => x.Id == id);
        // Le filtre par userId empêche de supprimer l'avis d'un autre client.
        if (a is null || (userId is not null && a.UtilisateurId != userId)) return Resultat.Echec("Avis introuvable.");
        _db.Avis.Remove(a);
        return await EnregistrerAsync("Avis supprimé.");
    }

    public Task<List<Avis>> DerniersAvisAsync(int max = 100) =>
        _db.Avis.AsNoTracking().Include(a => a.Livre).Include(a => a.Utilisateur)
            .OrderByDescending(a => a.Date).Take(max).ToListAsync();

    // =====================================================================
    // NUMÉRIQUE
    // =====================================================================

    private IQueryable<LigneCommande> AchatsNumeriques(string userId) =>
        _db.LignesCommande.Where(l => l.Format == FormatLivre.Numerique
            && l.Commande!.UtilisateurId == userId
            && l.Commande.Statut != StatutCommande.Annulee && l.Commande.Statut != StatutCommande.Remboursee);

    public async Task<bool> PeutLireAsync(string userId, int livreId)
    {
        if (!await _db.Livres.AnyAsync(l => l.Id == livreId && l.FichierNumerique != null)) return false;
        if (await AchatsNumeriques(userId).AnyAsync(l => l.LivreId == livreId)) return true;
        // Location : la règle (statut + date d'échéance) vit dans le module Locations.
        return await _locations.AAccesNumeriqueAsync(userId, livreId);
    }

    public async Task<List<LectureNumerique>> MesLecturesAsync(string userId)
    {
        var maintenant = DateTime.UtcNow;
        var achetes = await AchatsNumeriques(userId).Select(l => l.LivreId).Distinct().ToListAsync();
        var locations = await _db.Locations.AsNoTracking()
            .Where(l => l.UtilisateurId == userId && l.Format == FormatLivre.Numerique
                        && l.Statut == StatutLocation.EnCours && l.DateEcheance > maintenant)
            .Select(l => new { l.LivreId, l.DateEcheance })
            .ToListAsync();

        var ids = achetes.Concat(locations.Select(l => l.LivreId)).Distinct().ToList();
        var livres = await _db.Livres.AsNoTracking().Include(l => l.Auteur)
            .Where(l => ids.Contains(l.Id) && l.FichierNumerique != null)
            .OrderBy(l => l.Titre).ToListAsync();

        return livres.Select(l => new LectureNumerique(
            l,
            achetes.Contains(l.Id),
            locations.Where(x => x.LivreId == l.Id).Max(x => x.DateEcheance))).ToList();
    }
}
