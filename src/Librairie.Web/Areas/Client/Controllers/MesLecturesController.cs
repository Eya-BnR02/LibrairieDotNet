using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Client.Controllers;

/// <summary>« Mes lectures » : livres numériques achetés ou loués que le client peut lire en ligne.</summary>
[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class MesLecturesController : Controller
{
    private readonly ICatalogueGestion _catalogue;

    public MesLecturesController(ICatalogueGestion catalogue) => _catalogue = catalogue;

    public async Task<IActionResult> Index() =>
        View(await _catalogue.MesLecturesAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
}
