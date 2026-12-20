using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Controllers;

/// <summary>Lecteur en ligne des livres numériques (PDF). L'accès est revérifié à chaque requête.</summary>
[Authorize]
public class LecteurController : Controller
{
    private readonly ICatalogueGestion _catalogue;
    private readonly IWebHostEnvironment _env;

    public LecteurController(ICatalogueGestion catalogue, IWebHostEnvironment env)
    {
        _catalogue = catalogue;
        _env = env;
    }

    private Task<bool> AutoriseAsync(int livreId)
    {
        if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Employe)) return Task.FromResult(true);
        return _catalogue.PeutLireAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, livreId);
    }

    public async Task<IActionResult> Lire(int id)
    {
        var livre = await _catalogue.TrouverLivreAsync(id);
        if (livre?.FichierNumerique is null) return NotFound();

        if (!await AutoriseAsync(id))
        {
            TempData["Error"] = "Vous n'avez pas (ou plus) accès à ce livre numérique. Achetez-le ou louez-le pour le lire.";
            return RedirectToAction("Details", "Livres", new { area = "", id });
        }
        return View(livre);
    }

    // Le PDF n'est jamais dans wwwroot : il passe toujours par ce contrôle d'accès.
    public async Task<IActionResult> Fichier(int id)
    {
        var livre = await _catalogue.TrouverLivreAsync(id);
        if (livre?.FichierNumerique is null) return NotFound();
        if (!await AutoriseAsync(id)) return Forbid();

        var chemin = StockageCatalogue.Chemin(StockageCatalogue.DossierNumerique(_env), livre.FichierNumerique);
        if (!System.IO.File.Exists(chemin)) return NotFound();

        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(chemin, "application/pdf", enableRangeProcessing: true);
    }
}
