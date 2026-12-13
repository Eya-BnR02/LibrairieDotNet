using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Client.Controllers;

/// <summary>PROVISOIRE : page de test en attendant le catalogue public.</summary>
[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class BoutiqueController : Controller
{
    private readonly ICatalogueService _catalogue;

    public BoutiqueController(ICatalogueService catalogue) => _catalogue = catalogue;

    public async Task<IActionResult> Index() => View(await _catalogue.ListerAsync());
}
