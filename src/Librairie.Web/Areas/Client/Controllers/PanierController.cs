using System.Globalization;
using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Client.Controllers;

[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class PanierController : Controller
{
    private const string CarteDeTest = "4242424242424242";
    private readonly IAchatService _achats;

    public PanierController(IAchatService achats) => _achats = achats;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await _achats.PanierAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ajouter(int livreId, FormatLivre format)
    {
        var r = await _achats.AjouterAsync(UserId, livreId, format);
        TempData[r.Succes ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Modifier(int ligneId, int quantite)
    {
        await _achats.ModifierQuantiteAsync(UserId, ligneId, quantite);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Paiement()
    {
        var model = new PaiementViewModel();
        if (!await RemplirAsync(model)) return RedirectToAction(nameof(Index));
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Paiement(PaiementViewModel model, string totalAffiche)
    {
        if (ModelState.IsValid)
        {
            if (model.NumeroCarte.Replace(" ", "") != CarteDeTest)
                ModelState.AddModelError(nameof(model.NumeroCarte), "Carte refusée. Utilisez la carte de test.");
            else if (!DateTime.TryParseExact(model.Expiration, "MM/yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                     || date.AddMonths(1) <= DateTime.Today)
                ModelState.AddModelError(nameof(model.Expiration), "Carte expirée.");
        }

        if (!ModelState.IsValid)
        {
            if (!await RemplirAsync(model)) return RedirectToAction(nameof(Index));
            return View(model);
        }

        // Format invariant : indépendant de la langue du serveur (virgule ou point).
        decimal.TryParse(totalAffiche, NumberStyles.Number, CultureInfo.InvariantCulture, out var total);
        var r = await _achats.PayerAsync(UserId, total);
        TempData[r.Succes ? "Success" : "Error"] = r.Message;

        return r.Succes
            ? RedirectToAction("Details", "Commandes", new { id = r.CommandeId })
            : RedirectToAction(nameof(Index));
    }

    private async Task<bool> RemplirAsync(PaiementViewModel model)
    {
        model.Articles = await _achats.PanierAsync(UserId);
        model.Total = model.Articles.Sum(a => a.SousTotal);
        return model.Articles.Count > 0;
    }
}
