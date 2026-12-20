using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class AuteursController : Controller
{
    private readonly ICatalogueGestion _catalogue;

    public AuteursController(ICatalogueGestion catalogue) => _catalogue = catalogue;

    private void Message(Resultat r) => TempData[r.Succes ? "Success" : "Error"] = r.Message;

    public async Task<IActionResult> Index() => View(await _catalogue.ListerAuteursAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Creer(AuteurFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Données invalides.";
            return RedirectToAction(nameof(Index));
        }
        Message(await _catalogue.EnregistrerAuteurAsync(new Auteur { Nom = model.Nom, Biographie = model.Biographie }));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Modifier(int id)
    {
        var a = await _catalogue.TrouverAuteurAsync(id);
        if (a is null) return NotFound();
        return View(new AuteurFormViewModel { Id = a.Id, Nom = a.Nom, Biographie = a.Biographie });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Modifier(AuteurFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var r = await _catalogue.EnregistrerAuteurAsync(new Auteur { Id = model.Id, Nom = model.Nom, Biographie = model.Biographie });
        if (!r.Succes)
        {
            ModelState.AddModelError(string.Empty, r.Message);
            return View(model);
        }
        Message(r);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        Message(await _catalogue.SupprimerAuteurAsync(id));
        return RedirectToAction(nameof(Index));
    }
}
