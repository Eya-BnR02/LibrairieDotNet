using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Client.Controllers;

[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class CommandesController : Controller
{
    private readonly IAchatService _achats;

    public CommandesController(IAchatService achats) => _achats = achats;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await _achats.CommandesAsync(UserId));

    public async Task<IActionResult> Bibliotheque() => View(await _achats.BibliothequeAsync(UserId));

    // Le filtre par UserId empêche de lire la commande d'un autre client.
    public async Task<IActionResult> Details(int id)
    {
        var commande = await _achats.CommandeAsync(id, UserId);
        return commande is null ? NotFound() : View(commande);
    }

    public async Task<IActionResult> Facture(int id)
    {
        var commande = await _achats.CommandeAsync(id, UserId);
        return commande is null ? NotFound() : View(commande);
    }
}
