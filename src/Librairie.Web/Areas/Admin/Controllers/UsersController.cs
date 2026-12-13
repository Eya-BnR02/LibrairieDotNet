using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;

    public UsersController(UserManager<ApplicationUser> users) => _users = users;

    public async Task<IActionResult> Index(string? q)
    {
        var query = _users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(u => u.Email!.Contains(q) || u.FirstName.Contains(q) || u.LastName.Contains(q));
        }

        var list = await query.OrderByDescending(u => u.CreatedAt).Take(200).ToListAsync();

        var model = new UsersIndexViewModel
        {
            Query = q,
            CurrentUserId = _users.GetUserId(User) ?? string.Empty
        };

        foreach (var u in list)
        {
            var roles = await _users.GetRolesAsync(u);
            model.Users.Add(new UserListItemViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                PhoneNumber = u.PhoneNumber,
                Role = roles.FirstOrDefault() ?? string.Empty,
                IsActive = u.IsActive,
                EmailConfirmed = u.EmailConfirmed,
                PhoneConfirmed = u.PhoneNumberConfirmed,
                CreatedAt = u.CreatedAt
            });
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string userId, string role)
    {
        if (!Roles.All.Contains(role))
        {
            TempData["Error"] = "Rôle invalide.";
            return RedirectToAction(nameof(Index));
        }

        if (userId == _users.GetUserId(User))
        {
            TempData["Error"] = "Vous ne pouvez pas modifier votre propre rôle.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(userId);
        if (user is null) return NotFound();

        var current = await _users.GetRolesAsync(user);
        await _users.RemoveFromRolesAsync(user, current);
        await _users.AddToRoleAsync(user, role);

        TempData["Success"] = $"Le rôle de {user.FullName} est maintenant « {role} ».";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string userId)
    {
        if (userId == _users.GetUserId(User))
        {
            TempData["Error"] = "Vous ne pouvez pas désactiver votre propre compte.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(userId);
        if (user is null) return NotFound();

        user.IsActive = !user.IsActive;
        user.LockoutEnabled = true;
        user.LockoutEnd = user.IsActive ? null : DateTimeOffset.MaxValue;
        await _users.UpdateAsync(user);
        await _users.UpdateSecurityStampAsync(user); // invalide les sessions ouvertes

        TempData["Success"] = user.IsActive
            ? $"Le compte de {user.FullName} est réactivé."
            : $"Le compte de {user.FullName} est désactivé.";
        return RedirectToAction(nameof(Index));
    }
}
