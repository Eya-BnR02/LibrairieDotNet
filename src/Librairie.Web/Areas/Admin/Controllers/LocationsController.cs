using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class LocationsController : Controller
{
    private readonly ILocationService _locations;

    public LocationsController(ILocationService locations) => _locations = locations;

    // Liste filtrable par statut et par texte
    public async Task<IActionResult> Index(StatutLocation? statut, string? q) =>
        View(new LocationsAdminViewModel
        {
            Statut = statut,
            Query = q,
            Locations = await _locations.RechercherAsync(statut, q)
        });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Valider(int id) => Retour(await _locations.ValiderAsync(id));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retirer(int id) => Retour(await _locations.RetirerAsync(id));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retourner(int id) => Retour(await _locations.RetournerAsync(id));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id) => Retour(await _locations.AnnulerAsync(id, null));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Encaisser(int id) => Retour(await _locations.EncaisserPenaliteAsync(id));

    // Réservé à l'administrateur (pas aux employés)
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> AnnulerPenalite(int id) => Retour(await _locations.AnnulerPenaliteAsync(id));

    // Lance la tâche automatique tout de suite (utile pour la démo au prof)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Verifier()
    {
        await _locations.TraiterEcheancesAsync();
        TempData["Success"] = "Échéances vérifiées.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Retour(Resultat r)
    {
        TempData[r.Succes ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }
}
