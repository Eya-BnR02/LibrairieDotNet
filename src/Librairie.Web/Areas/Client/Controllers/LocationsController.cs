using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Client.Controllers;

[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class LocationsController : Controller
{
    private readonly ILocationService _locations;

    public LocationsController(ILocationService locations) => _locations = locations;

    // L'identité vient du cookie, jamais du formulaire. EN: user id from the auth cookie.
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // « Mes locations »
    public async Task<IActionResult> Index() => View(await _locations.MesLocationsAsync(UserId));

    // Page « Louer un livre »
    public async Task<IActionResult> Louer() => View(await _locations.OffresAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int livreId, FormatLivre format, int dureeJours)
    {
        var r = await _locations.LouerAsync(UserId, livreId, format, dureeJours);
        Message(r);
        return RedirectToAction(r.Succes ? nameof(Index) : nameof(Louer));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MePrevenir(int livreId)
    {
        Message(await _locations.MePrevenirAsync(UserId, livreId));
        return RedirectToAction(nameof(Louer));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Prolonger(int id)
    {
        Message(await _locations.ProlongerAsync(id, UserId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        Message(await _locations.AnnulerAsync(id, UserId));
        return RedirectToAction(nameof(Index));
    }

    // Affiche le résultat grâce à la vue partagée _Alerts
    private void Message(Resultat r) => TempData[r.Succes ? "Success" : "Error"] = r.Message;
}
