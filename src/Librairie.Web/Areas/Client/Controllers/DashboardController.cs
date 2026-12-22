using System.Security.Claims;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Web.Areas.Client.Controllers;

[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class DashboardController : Controller
{
    private readonly AppDbContext _db;
    private readonly ICatalogueGestion _catalogue;

    public DashboardController(AppDbContext db, ICatalogueGestion catalogue)
    {
        _db = db;
        _catalogue = catalogue;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var locations = _db.Locations.AsNoTracking().Where(l => l.UtilisateurId == userId);
        var penalites = await locations.Where(l => !l.PenaliteAnnulee && !l.PenalitePayee).Select(l => l.Penalite).ToListAsync();

        return View(new ClientDashboardViewModel
        {
            LocationsEnCours = await locations.CountAsync(l => l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard),
            LocationsEnAttente = await locations.CountAsync(l => l.Statut == StatutLocation.Demandee || l.Statut == StatutLocation.Validee),
            Commandes = await _db.Commandes.CountAsync(c => c.UtilisateurId == userId),
            LivresNumeriques = (await _catalogue.MesLecturesAsync(userId)).Count,
            PenaliteDue = penalites.Sum()
        });
    }
}
