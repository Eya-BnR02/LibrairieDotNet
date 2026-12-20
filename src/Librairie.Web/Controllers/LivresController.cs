using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Controllers;

/// <summary>Catalogue public : liste, recherche, fiche d'un livre et avis (module Catalogue).</summary>
// Pas de [Authorize] sur la classe : la liste et les fiches sont publiques.
// Seules les actions d'avis exigent un client connecté.
public class LivresController : Controller
{
    private readonly ICatalogueGestion _catalogue;

    public LivresController(ICatalogueGestion catalogue) => _catalogue = catalogue;

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool EstPersonnel => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Employe);

    public async Task<IActionResult> Index(string? q, int? categorieId, int? auteurId, FormatLivre? format, string? tri, int page = 1)
    {
        var recherche = new RechercheLivres(q, categorieId, auteurId, format, tri, page, 12);
        return View(new CatalogueIndexViewModel
        {
            Recherche = recherche,
            Page = await _catalogue.RechercherLivresAsync(recherche),
            Categories = await _catalogue.ListerCategoriesAsync(),
            Auteurs = await _catalogue.ListerAuteursAsync()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var livre = await _catalogue.TrouverLivreAsync(id);
        // Un livre archivé n'est visible que par le personnel.
        if (livre is null || (!livre.EstActif && !EstPersonnel)) return NotFound();

        var model = new LivreDetailsViewModel
        {
            Livre = livre,
            Resume = await _catalogue.ResumeAvisAsync(id),
            Avis = await _catalogue.AvisDuLivreAsync(id),
            Connecte = User.Identity?.IsAuthenticated == true,
            EstClient = User.IsInRole(Roles.Client),
            NbExemplairesLouables = livre.Exemplaires.Count(e => e.Etat != EtatExemplaire.HorsService)
        };

        if (UserId is string uid)
        {
            if (model.EstClient)
            {
                model.PeutLire = await _catalogue.PeutLireAsync(uid, id);
                model.MonAvis = await _catalogue.MonAvisAsync(id, uid);
                var droit = await _catalogue.PeutDonnerAvisAsync(id, uid);
                model.PeutDonnerAvis = droit.Succes;
                model.RaisonAvis = droit.Succes ? null : droit.Message;
            }
            else if (EstPersonnel)
            {
                model.PeutLire = livre.FichierNumerique is not null;   // le personnel peut consulter le PDF
            }
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Client)]
    public async Task<IActionResult> DonnerAvis(int livreId, int note, string? commentaire)
    {
        var r = await _catalogue.DonnerAvisAsync(livreId, UserId!, note, commentaire);
        TempData[r.Succes ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Details), new { id = livreId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Client)]
    public async Task<IActionResult> SupprimerAvis(int id, int livreId)
    {
        var r = await _catalogue.SupprimerAvisAsync(id, UserId!);   // seulement ses propres avis
        TempData[r.Succes ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Details), new { id = livreId });
    }
}
