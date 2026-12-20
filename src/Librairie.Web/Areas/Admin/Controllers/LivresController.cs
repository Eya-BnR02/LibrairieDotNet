using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.Helpers;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class LivresController : Controller
{
    private readonly ICatalogueGestion _catalogue;
    private readonly IWebHostEnvironment _env;

    public LivresController(ICatalogueGestion catalogue, IWebHostEnvironment env)
    {
        _catalogue = catalogue;
        _env = env;
    }

    private void Message(Resultat r) => TempData[r.Succes ? "Success" : "Error"] = r.Message;

    // ------------------------------------------------------------ Liste
    public async Task<IActionResult> Index(string? q, int? categorieId, string? tri, int page = 1)
    {
        var recherche = new RechercheLivres(q, categorieId, null, null, tri, page, 15);
        return View(new LivresAdminViewModel
        {
            Recherche = recherche,
            Page = await _catalogue.RechercherLivresAsync(recherche, inclureArchives: true),
            Categories = await _catalogue.ListerCategoriesAsync()
        });
    }

    // --------------------------------------------------- Création / édition
    public async Task<IActionResult> Creer() => View("Formulaire", await Remplir(new LivreFormViewModel()));

    public async Task<IActionResult> Modifier(int id)
    {
        var l = await _catalogue.TrouverLivreAsync(id);
        if (l is null) return NotFound();

        return View("Formulaire", await Remplir(new LivreFormViewModel
        {
            Id = l.Id, Titre = l.Titre, Isbn = l.Isbn, Description = l.Description, Editeur = l.Editeur,
            AnneePublication = l.AnneePublication, Langue = l.Langue, NbPages = l.NbPages,
            AuteurId = l.AuteurId, CategorieId = l.CategorieId,
            PrixPapier = LivreFormViewModel.FormaterPrix(l.PrixPapier),
            PrixNumerique = LivreFormViewModel.FormaterPrix(l.PrixNumerique),
            LouableNumerique = l.LouableNumerique,
            CouvertureActuelle = l.Couverture, PdfActuel = l.FichierNumerique
        }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(StockageCatalogue.TaillePdfMax + 5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = StockageCatalogue.TaillePdfMax + 5 * 1024 * 1024)]
    public async Task<IActionResult> Enregistrer(LivreFormViewModel model)
    {
        if (!LivreFormViewModel.TryPrix(model.PrixPapier, out var prixPapier))
            ModelState.AddModelError(nameof(model.PrixPapier), "Prix invalide (ex. 24.500).");
        if (!LivreFormViewModel.TryPrix(model.PrixNumerique, out var prixNum))
            ModelState.AddModelError(nameof(model.PrixNumerique), "Prix invalide (ex. 12.000).");

        // Ce qui est déjà enregistré pour ce livre (on ne fait pas confiance aux champs cachés du formulaire).
        var existant = model.Id == 0 ? null : await _catalogue.TrouverLivreAsync(model.Id);
        if (model.Id != 0 && existant is null) return NotFound();

        string? couverture = existant?.Couverture, pdf = existant?.FichierNumerique;
        string? nouvelleCouverture = null, nouveauPdf = null;

        if (ModelState.IsValid)
        {
            if (model.FichierCouverture is { Length: > 0 })
            {
                var (nom, erreur) = await StockageCatalogue.EnregistrerCouvertureAsync(model.FichierCouverture, _env);
                if (erreur is not null) ModelState.AddModelError(nameof(model.FichierCouverture), erreur);
                nouvelleCouverture = nom;
            }
            if (model.FichierPdf is { Length: > 0 })
            {
                var (nom, erreur) = await StockageCatalogue.EnregistrerPdfAsync(model.FichierPdf, _env);
                if (erreur is not null) ModelState.AddModelError(nameof(model.FichierPdf), erreur);
                nouveauPdf = nom;
            }
        }

        if (ModelState.IsValid)
        {
            if (nouvelleCouverture is not null) couverture = nouvelleCouverture;
            else if (model.SupprimerCouverture) couverture = null;
            if (nouveauPdf is not null) pdf = nouveauPdf;
            else if (model.SupprimerPdf) pdf = null;

            var livre = new Livre
            {
                Id = model.Id, Titre = model.Titre, Isbn = model.Isbn, Description = model.Description?.Trim(),
                Editeur = model.Editeur?.Trim(), AnneePublication = model.AnneePublication, Langue = model.Langue.Trim(),
                NbPages = model.NbPages, AuteurId = model.AuteurId!.Value, CategorieId = model.CategorieId!.Value,
                PrixPapier = prixPapier, PrixNumerique = prixNum, LouableNumerique = model.LouableNumerique,
                Couverture = couverture, FichierNumerique = pdf
            };

            var r = await _catalogue.EnregistrerLivreAsync(livre);
            if (r.Succes)
            {
                // On nettoie les anciens fichiers seulement une fois la base à jour.
                if (existant is not null)
                {
                    if (existant.Couverture != couverture) StockageCatalogue.Supprimer(StockageCatalogue.DossierCouvertures(_env), existant.Couverture);
                    if (existant.FichierNumerique != pdf) StockageCatalogue.Supprimer(StockageCatalogue.DossierNumerique(_env), existant.FichierNumerique);
                }
                Message(r);
                // Un nouveau livre papier : on enchaîne sur les exemplaires.
                return model.Id == 0 ? RedirectToAction(nameof(Exemplaires), new { id = livre.Id }) : RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, r.Message);
        }

        // Échec : on supprime les fichiers qu'on vient d'écrire pour rien.
        StockageCatalogue.Supprimer(StockageCatalogue.DossierCouvertures(_env), nouvelleCouverture);
        StockageCatalogue.Supprimer(StockageCatalogue.DossierNumerique(_env), nouveauPdf);

        model.CouvertureActuelle = existant?.Couverture;
        model.PdfActuel = existant?.FichierNumerique;
        return View("Formulaire", await Remplir(model));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archiver(int id, bool actif)
    {
        Message(await _catalogue.ChangerActifAsync(id, actif));
        return RedirectToAction(nameof(Index));
    }

    // -------------------------------------------------------- Exemplaires
    public async Task<IActionResult> Exemplaires(int id)
    {
        var livre = await _catalogue.TrouverLivreAsync(id);
        if (livre is null) return NotFound();
        return View(new ExemplairesViewModel { Livre = livre, Exemplaires = await _catalogue.ListerExemplairesAsync(id) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AjouterExemplaires(int livreId, int nombre)
    {
        Message(await _catalogue.AjouterExemplairesAsync(livreId, nombre));
        return RedirectToAction(nameof(Exemplaires), new { id = livreId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerEtat(int id, int livreId, EtatExemplaire etat)
    {
        Message(await _catalogue.ChangerEtatExemplaireAsync(id, etat));
        return RedirectToAction(nameof(Exemplaires), new { id = livreId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerExemplaire(int id, int livreId)
    {
        // Suppression définitive : réservée à l'administrateur (l'employé peut mettre « hors service »).
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        Message(await _catalogue.SupprimerExemplaireAsync(id));
        return RedirectToAction(nameof(Exemplaires), new { id = livreId });
    }

    private async Task<LivreFormViewModel> Remplir(LivreFormViewModel m)
    {
        m.Auteurs = (await _catalogue.ListerAuteursAsync())
            .Select(a => new SelectListItem(a.Nom, a.Id.ToString(), a.Id == m.AuteurId)).ToList();
        m.Categories = (await _catalogue.ListerCategoriesAsync())
            .Select(c => new SelectListItem(c.Nom, c.Id.ToString(), c.Id == m.CategorieId)).ToList();
        return m;
    }
}
