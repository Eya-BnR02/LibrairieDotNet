using System.Net;
using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Librairie.Infrastructure.Services;

/// <summary>Toute la logique des locations est ici. EN: all rental logic lives here.</summary>
public class LocationService : ILocationService
{
    // ----- Règles métier (modifiables ici) / Business rules -----
    public const int Quota = 3;                      // locations actives max par client
    public const int JoursProlongation = 7;
    public const int JoursAvantRappel = 2;
    public const int HeuresPriorite = 48;            // délai réservé au client prévenu
    public const decimal PenaliteParJour = 1.000m;   // TND
    public static readonly int[] Durees = { 7, 14, 21 };

    // Une seule demande à la fois : évite que deux clients prennent le dernier exemplaire
    // ou qu'un double clic dépasse le quota. EN: lock, valid for a single server.
    private static readonly SemaphoreSlim Verrou = new(1, 1);

    private readonly AppDbContext _db;
    private readonly ICatalogueLocation _catalogue;
    private readonly IEmailService _email;
    private readonly ILogger<LocationService> _logger;

    public LocationService(AppDbContext db, ICatalogueLocation catalogue, IEmailService email,
        ILogger<LocationService> logger)
    {
        _db = db;
        _catalogue = catalogue;
        _email = email;
        _logger = logger;
    }

    // =====================================================================
    // CLIENT
    // =====================================================================

    public async Task<List<OffreLocation>> OffresAsync(string userId)
    {
        var offres = new List<OffreLocation>();
        foreach (var a in await _catalogue.ListerAsync())
        {
            var dispo = a.Format == FormatLivre.Numerique ? 1 : await DisponiblesAsync(a, userId);
            var enAttente = await _db.AttentesLivres.AnyAsync(x => x.UtilisateurId == userId && x.LivreId == a.LivreId);
            offres.Add(new OffreLocation(a, dispo, enAttente));
        }
        return offres;
    }

    public async Task<Resultat> LouerAsync(string userId, int livreId, FormatLivre format, int dureeJours)
    {
        // Ne jamais faire confiance au formulaire. EN: never trust posted values.
        if (!Durees.Contains(dureeJours)) return Resultat.Echec("Durée non autorisée.");

        var article = await _catalogue.TrouverAsync(livreId, format);
        if (article is null) return Resultat.Echec("Ce livre n'est pas disponible à la location.");

        await Verrou.WaitAsync();
        try
        {
            var mesLocations = await _db.Locations.Where(l => l.UtilisateurId == userId).ToListAsync();
            var maintenant = DateTime.UtcNow;

            // 1) Blocage : retard en cours ou pénalité non réglée
            if (mesLocations.Any(l => l.Statut == StatutLocation.EnRetard || l.PenaliteDue > 0
                    || (l.Statut == StatutLocation.EnCours && l.Format == FormatLivre.Papier
                        && l.DateEcheance?.Date < maintenant.Date)))
                return Resultat.Echec("Vous avez un retard ou une pénalité à régler : nouvelles locations bloquées.");

            // 2) Quota
            var actives = mesLocations.Where(l => l.EstActive).ToList();
            if (actives.Count >= Quota)
                return Resultat.Echec($"Vous avez déjà {Quota} locations en cours (maximum). Rendez un livre pour en louer un autre.");

            // 3) Pas deux fois le même livre dans le même format
            if (actives.Any(l => l.LivreId == livreId && l.Format == format))
                return Resultat.Echec("Vous louez déjà ce livre.");

            // 4) Disponibilité (papier seulement)
            if (format == FormatLivre.Papier && await DisponiblesAsync(article, userId) <= 0)
                return Resultat.Echec("Aucun exemplaire disponible. Cliquez sur « Me prévenir ».");

            var location = new Location
            {
                UtilisateurId = userId,
                LivreId = livreId,
                Titre = article.Titre,
                Format = format,
                DureeJours = dureeJours
            };

            // Numérique : pas de retrait, l'accès s'ouvre tout de suite.
            if (format == FormatLivre.Numerique)
            {
                location.Statut = StatutLocation.EnCours;
                location.DateRetrait = maintenant;
                location.DateEcheance = maintenant.AddDays(dureeJours);
            }
            else
            {
                // Le client a son livre : il quitte la liste d'attente.
                var attente = await _db.AttentesLivres
                    .Where(x => x.UtilisateurId == userId && x.LivreId == livreId).ToListAsync();
                _db.AttentesLivres.RemoveRange(attente);
            }

            _db.Locations.Add(location);
            await _db.SaveChangesAsync();

            return Resultat.Ok(format == FormatLivre.Numerique
                ? $"Accès à « {article.Titre} » ouvert pour {dureeJours} jours."
                : $"Demande envoyée pour « {article.Titre} ». Attendez la validation.");
        }
        finally
        {
            Verrou.Release();   // toujours libérer le verrou
        }
    }

    public async Task<Resultat> ProlongerAsync(int id, string userId)
    {
        // Le filtre par userId empêche de modifier la location d'un autre client.
        var l = await _db.Locations.FirstOrDefaultAsync(x => x.Id == id && x.UtilisateurId == userId);
        if (l?.DateEcheance is null) return Resultat.Echec("Location introuvable.");

        if (l.Statut != StatutLocation.EnCours || l.DateEcheance.Value.Date < DateTime.UtcNow.Date)
            return Resultat.Echec("Seule une location en cours, sans retard, peut être prolongée.");
        if (l.Prolongee) return Resultat.Echec("Cette location a déjà été prolongée.");
        if (l.Format == FormatLivre.Papier && await _db.AttentesLivres.AnyAsync(x => x.LivreId == l.LivreId))
            return Resultat.Echec("Prolongation refusée : un autre client attend ce livre.");

        l.DateEcheance = l.DateEcheance.Value.AddDays(JoursProlongation);
        l.Prolongee = true;
        l.RappelEnvoye = false;   // un nouveau rappel sera envoyé avant la nouvelle date
        return await EnregistrerAsync($"Location prolongée de {JoursProlongation} jours.");
    }

    public async Task<Resultat> MePrevenirAsync(string userId, int livreId)
    {
        var article = await _catalogue.TrouverAsync(livreId, FormatLivre.Papier);
        if (article is null) return Resultat.Echec("Livre introuvable.");

        if (await DisponiblesAsync(article, userId) > 0)
            return Resultat.Echec("Ce livre est disponible : vous pouvez le louer maintenant.");
        if (await _db.AttentesLivres.AnyAsync(x => x.UtilisateurId == userId && x.LivreId == livreId))
            return Resultat.Echec("Vous êtes déjà sur la liste d'attente.");
        if (await _db.Locations.AnyAsync(l => l.UtilisateurId == userId && l.LivreId == livreId
                && l.Format == FormatLivre.Papier
                && l.Statut != StatutLocation.Retournee && l.Statut != StatutLocation.Annulee))
            return Resultat.Echec("Vous louez déjà ce livre.");

        _db.AttentesLivres.Add(new AttenteLivre { UtilisateurId = userId, LivreId = livreId, Titre = article.Titre });
        return await EnregistrerAsync("Vous serez prévenu dès que le livre sera disponible.");
    }

    public Task<List<Location>> MesLocationsAsync(string userId) =>
        _db.Locations.AsNoTracking()
            .Where(l => l.UtilisateurId == userId)
            .OrderByDescending(l => l.DateDemande)
            .ToListAsync();

    public Task<bool> AAccesNumeriqueAsync(string userId, int livreId)
    {
        var maintenant = DateTime.UtcNow;
        // On vérifie aussi la date : l'accès se ferme même avant le passage de la tâche automatique.
        return _db.Locations.AnyAsync(l => l.UtilisateurId == userId && l.LivreId == livreId
            && l.Format == FormatLivre.Numerique && l.Statut == StatutLocation.EnCours
            && l.DateEcheance > maintenant);
    }

    // =====================================================================
    // EMPLOYÉ / ADMIN
    // =====================================================================

    public Task<List<Location>> RechercherAsync(StatutLocation? statut, string? q)
    {
        var query = _db.Locations.AsNoTracking().Include(l => l.Utilisateur).AsQueryable();

        if (statut is not null)
            query = query.Where(l => l.Statut == statut);

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(l => l.Titre.Contains(q) || l.Utilisateur!.Email!.Contains(q)
                                     || l.Utilisateur.FirstName.Contains(q)
                                     || l.Utilisateur.LastName.Contains(q));
        }

        return query.OrderByDescending(l => l.DateDemande).Take(200).ToListAsync();
    }

    public async Task<Resultat> ValiderAsync(int id)
    {
        var l = await TrouverAsync(id);
        if (l?.Statut != StatutLocation.Demandee) return Resultat.Echec("Action impossible sur cette location.");

        l.Statut = StatutLocation.Validee;
        var r = await EnregistrerAsync("Location validée.");
        if (r.Succes)
            await PrevenirAsync(l.UtilisateurId, "Votre location est validée",
                $"« {l.Titre} » est prêt : passez le retirer au magasin.");
        return r;
    }

    public async Task<Resultat> RetirerAsync(int id)
    {
        var l = await TrouverAsync(id);
        if (l?.Statut != StatutLocation.Validee) return Resultat.Echec("La location doit d'abord être validée.");

        l.Statut = StatutLocation.EnCours;
        l.DateRetrait = DateTime.UtcNow;
        l.DateEcheance = l.DateRetrait.Value.AddDays(l.DureeJours);   // date de retour calculée ici
        return await EnregistrerAsync("Retrait enregistré.");
    }

    public async Task<Resultat> RetournerAsync(int id)
    {
        var l = await TrouverAsync(id);
        if (l is null || l.Format != FormatLivre.Papier
                      || l.Statut is not (StatutLocation.EnCours or StatutLocation.EnRetard))
            return Resultat.Echec("Aucun livre à retourner pour cette location.");

        l.DateRetour = DateTime.UtcNow;
        CalculerPenalite(l, l.DateRetour.Value);   // montant final
        l.Statut = StatutLocation.Retournee;       // l'exemplaire redevient disponible

        var r = await EnregistrerAsync(l.PenaliteDue > 0
            ? $"Retour enregistré. Pénalité à encaisser : {l.PenaliteDue:0.000} TND."
            : "Retour enregistré.");
        if (r.Succes) await PrevenirSuivantAsync(l.LivreId);
        return r;
    }

    public async Task<Resultat> AnnulerAsync(int id, string? userId)
    {
        var l = await TrouverAsync(id);
        if (l is null || (userId != null && l.UtilisateurId != userId))
            return Resultat.Echec("Location introuvable.");
        if (l.Statut is not (StatutLocation.Demandee or StatutLocation.Validee))
            return Resultat.Echec("On ne peut plus annuler après le retrait.");

        l.Statut = StatutLocation.Annulee;
        var r = await EnregistrerAsync("Location annulée.");
        if (r.Succes) await PrevenirSuivantAsync(l.LivreId);
        return r;
    }

    public async Task<Resultat> EncaisserPenaliteAsync(int id)
    {
        var l = await TrouverAsync(id);
        // On encaisse après le retour, quand le montant ne change plus.
        if (l is null || l.Statut != StatutLocation.Retournee || l.PenaliteDue <= 0)
            return Resultat.Echec("Aucune pénalité à encaisser.");

        l.PenalitePayee = true;
        return await EnregistrerAsync("Pénalité encaissée.");
    }

    public async Task<Resultat> AnnulerPenaliteAsync(int id)
    {
        var l = await TrouverAsync(id);
        if (l is null || l.PenaliteDue <= 0) return Resultat.Echec("Aucune pénalité à annuler.");

        l.PenaliteAnnulee = true;
        return await EnregistrerAsync("Pénalité annulée.");
    }

    // =====================================================================
    // TÂCHE AUTOMATIQUE / BACKGROUND JOB
    // =====================================================================

    public async Task TraiterEcheancesAsync(CancellationToken ct = default)
    {
        var maintenant = DateTime.UtcNow;
        var ouvertes = await _db.Locations
            .Where(l => l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard)
            .ToListAsync(ct);

        // 1) Expirations numériques et retards papier
        foreach (var l in ouvertes)
        {
            if (l.Format == FormatLivre.Numerique)
            {
                if (l.DateEcheance <= maintenant)
                {
                    l.Statut = StatutLocation.Retournee;   // fermeture automatique, sans pénalité
                    l.DateRetour = l.DateEcheance;
                }
            }
            else if (l.DateEcheance?.Date < maintenant.Date)
            {
                l.Statut = StatutLocation.EnRetard;
                CalculerPenalite(l, maintenant);           // recalculée chaque jour
            }
        }
        await _db.SaveChangesAsync(ct);

        // 2) Rappels avant l'échéance
        var limite = maintenant.Date.AddDays(JoursAvantRappel + 1);
        foreach (var l in ouvertes.Where(l => l.Statut == StatutLocation.EnCours && !l.RappelEnvoye
                                              && l.DateEcheance < limite))
        {
            var envoye = await PrevenirAsync(l.UtilisateurId, "Rappel : fin de location bientôt",
                $"Votre location de « {l.Titre} » se termine le {l.DateEcheance!.Value.ToLocalTime():dd/MM/yyyy}.");
            if (!envoye) continue;                         // on réessaiera au prochain passage

            l.RappelEnvoye = true;
            await _db.SaveChangesAsync(ct);
        }

        // 3) Priorité expirée (48 h sans louer) : on passe au suivant
        var seuil = maintenant.AddHours(-HeuresPriorite);
        var expirees = await _db.AttentesLivres.Where(a => a.DateNotification < seuil).ToListAsync(ct);
        _db.AttentesLivres.RemoveRange(expirees);
        await _db.SaveChangesAsync(ct);

        // 4) Prévenir pour les livres redevenus disponibles (rattrape aussi un e-mail échoué)
        var livres = await _db.AttentesLivres.Select(a => a.LivreId).Distinct().ToListAsync(ct);
        foreach (var livreId in livres)
            await PrevenirSuivantAsync(livreId);
    }

    // =====================================================================
    // MÉTHODES PRIVÉES / HELPERS
    // =====================================================================

    private Task<Location?> TrouverAsync(int id) => _db.Locations.FirstOrDefaultAsync(l => l.Id == id);

    // Disponibles = stock - locations actives - places réservées aux AUTRES clients prévenus.
    private async Task<int> DisponiblesAsync(ArticleLocation a, string? userId)
    {
        var occupes = await _db.Locations.CountAsync(l => l.LivreId == a.LivreId && l.Format == FormatLivre.Papier
            && l.Statut != StatutLocation.Retournee && l.Statut != StatutLocation.Annulee);
        var seuil = DateTime.UtcNow.AddHours(-HeuresPriorite);
        var reserves = await _db.AttentesLivres.CountAsync(x => x.LivreId == a.LivreId
            && x.UtilisateurId != userId && x.DateNotification >= seuil);
        return Math.Max(0, a.NbExemplaires - occupes - reserves);
    }

    // Prévient les premiers de la file, un par exemplaire libre.
    private async Task PrevenirSuivantAsync(int livreId)
    {
        var article = await _catalogue.TrouverAsync(livreId, FormatLivre.Papier);
        if (article is null) return;

        // userId null : toutes les réservations déjà faites sont comptées.
        var libres = await DisponiblesAsync(article, null);
        var suivants = await _db.AttentesLivres
            .Where(a => a.LivreId == livreId && a.DateNotification == null)
            .OrderBy(a => a.DateInscription)
            .Take(libres)
            .ToListAsync();

        foreach (var a in suivants)
        {
            var envoye = await PrevenirAsync(a.UtilisateurId, "Un livre que vous attendez est disponible",
                $"« {a.Titre} » est disponible. Il vous est réservé pendant {HeuresPriorite} heures.");
            if (!envoye) continue;

            a.DateNotification = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    // Envoie un e-mail ; une panne d'e-mail ne doit jamais bloquer un retour.
    private async Task<bool> PrevenirAsync(string userId, string sujet, string message)
    {
        try
        {
            var email = await _db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
            if (email is null) return false;

            await _email.SendAsync(email, sujet, $"<p>{WebUtility.HtmlEncode(message)}</p>");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Envoi de l'e-mail impossible : {Sujet}", sujet);
            return false;
        }
    }

    // 1 TND par jour entier de retard (le jour de l'échéance n'est pas compté).
    private static void CalculerPenalite(Location l, DateTime fin)
    {
        if (l.DateEcheance is null) return;
        var jours = (fin.Date - l.DateEcheance.Value.Date).Days;
        if (jours > 0) l.Penalite = jours * PenaliteParJour;
    }

    private async Task<Resultat> EnregistrerAsync(string message)
    {
        try
        {
            await _db.SaveChangesAsync();
            return Resultat.Ok(message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Resultat.Echec("La location vient d'être modifiée. Actualisez la page.");
        }
    }
}
