using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.AdminOuEmploye)]
public class DashboardController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly AppDbContext _db;

    public DashboardController(UserManager<ApplicationUser> users, AppDbContext db)
    {
        _users = users;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel
        {
            TotalUsers = await _users.Users.CountAsync(),
            Clients = (await _users.GetUsersInRoleAsync(Roles.Client)).Count,
            Employes = (await _users.GetUsersInRoleAsync(Roles.Employe)).Count,

            // Catalogue (Sharaf)
            LivresActifs = await _db.Livres.CountAsync(l => l.EstActif),
            ExemplairesLouables = await _db.Exemplaires.CountAsync(e => e.Etat != EtatExemplaire.HorsService),
            NbAvis = await _db.Avis.CountAsync(),

            // Locations (Dhia)
            LocationsADemander = await _db.Locations.CountAsync(l => l.Statut == StatutLocation.Demandee),
            LocationsARetirer = await _db.Locations.CountAsync(l => l.Statut == StatutLocation.Validee),
            LocationsEnCours = await _db.Locations.CountAsync(l => l.Statut == StatutLocation.EnCours),
            LocationsEnRetard = await _db.Locations.CountAsync(l => l.Statut == StatutLocation.EnRetard),

            // Achats (Amine)
            CommandesATraiter = await _db.Commandes.CountAsync(c =>
                c.Statut == StatutCommande.Payee || c.Statut == StatutCommande.PreteARetirer)
        };
        return View(model);
    }
}
