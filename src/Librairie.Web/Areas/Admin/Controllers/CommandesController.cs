using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class CommandesController : Controller
{
    private readonly IAchatService _achats;

    public CommandesController(IAchatService achats) => _achats = achats;

    public async Task<IActionResult> Index(StatutCommande? statut, string? q) =>
        View(new CommandesAdminViewModel
        {
            Statut = statut,
            Query = q,
            Commandes = await _achats.RechercherAsync(statut, q)
        });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Statut(int id, StatutCommande nouveau)
    {
        // Annuler et rembourser sont réservés à l'administrateur.
        if (nouveau is StatutCommande.Annulee or StatutCommande.Remboursee && !User.IsInRole(Roles.Admin))
            return Forbid();

        var r = await _achats.ChangerStatutAsync(id, nouveau);
        TempData[r.Succes ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }
}
