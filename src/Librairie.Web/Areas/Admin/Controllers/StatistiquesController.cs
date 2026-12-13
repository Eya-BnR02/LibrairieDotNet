using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Infrastructure.Data;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class StatistiquesController : Controller
{
    private readonly AppDbContext _db;

    public StatistiquesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var debutMois = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var debut = debutMois.AddMonths(-5);

        // Les commandes annulées ou remboursées ne comptent pas.
        var valides = _db.Commandes.AsNoTracking()
            .Where(c => c.Statut != StatutCommande.Annulee && c.Statut != StatutCommande.Remboursee);

        var recentes = await valides.Where(c => c.DateCommande >= debut)
            .Select(c => new { c.DateCommande, c.Total })
            .ToListAsync();

        var ventes = await valides.SelectMany(c => c.Lignes)
            .GroupBy(l => new { l.LivreId, l.Titre })
            .Select(g => new { g.Key.Titre, Quantite = g.Sum(l => l.Quantite) })
            .OrderByDescending(v => v.Quantite)
            .Take(5)
            .ToListAsync();

        var model = new StatistiquesViewModel
        {
            RevenusDuMois = recentes.Where(c => c.DateCommande >= debutMois).Sum(c => c.Total),
            CommandesDuMois = recentes.Count(c => c.DateCommande >= debutMois),
            ARetirer = await _db.Commandes.CountAsync(c => c.Statut == StatutCommande.PreteARetirer),
            Utilisateurs = await _db.Users.CountAsync(),
            MeilleuresVentes = ventes.Select(v => new LivreVendu(v.Titre, v.Quantite)).ToList(),
            Revenus = Enumerable.Range(0, 6).Select(i =>
            {
                var mois = debut.AddMonths(i);
                var montant = recentes.Where(c => c.DateCommande.Year == mois.Year && c.DateCommande.Month == mois.Month).Sum(c => c.Total);
                return new RevenuMensuel(mois.ToString("MM/yyyy"), montant);
            }).ToList()
        };

        return View(model);
    }
}
