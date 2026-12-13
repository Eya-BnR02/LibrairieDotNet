using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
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

    public DashboardController(UserManager<ApplicationUser> users) => _users = users;

    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel
        {
            TotalUsers = await _users.Users.CountAsync(),
            Clients = (await _users.GetUsersInRoleAsync(Roles.Client)).Count,
            Employes = (await _users.GetUsersInRoleAsync(Roles.Employe)).Count
        };
        return View(model);
    }
}
