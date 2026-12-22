using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class CategoriesController : Controller
{
    private readonly ICatalogueGestion _catalogue;

    public CategoriesController(ICatalogueGestion catalogue) => _catalogue = catalogue;

    private void Message(Resultat r) => TempData[r.Succes ? "Success" : "Error"] = r.Message;

    public async Task<IActionResult> Index() => View(await _catalogue.ListerCategoriesAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Creer(CategorieFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Données invalides.";
            return RedirectToAction(nameof(Index));
        }
        Message(await _catalogue.EnregistrerCategorieAsync(new Categorie { Nom = model.Nom, Description = model.Description }));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Modifier(int id)
    {
        var c = await _catalogue.TrouverCategorieAsync(id);
        if (c is null) return NotFound();
        return View(new CategorieFormViewModel { Id = c.Id, Nom = c.Nom, Description = c.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Modifier(CategorieFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var r = await _catalogue.EnregistrerCategorieAsync(new Categorie { Id = model.Id, Nom = model.Nom, Description = model.Description });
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
        Message(await _catalogue.SupprimerCategorieAsync(id));
        return RedirectToAction(nameof(Index));
    }
}
