using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Admin.Controllers;

/// <summary>Modération des avis clients.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class AvisController : Controller
{
    private readonly ICatalogueGestion _catalogue;

    public AvisController(ICatalogueGestion catalogue) => _catalogue = catalogue;

    public async Task<IActionResult> Index() => View(await _catalogue.DerniersAvisAsync(200));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id)
    {
        var r = await _catalogue.SupprimerAvisAsync(id, null);   // null = personnel
        TempData[r.Succes ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }
}
