using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Librairie.Application.Interfaces;
using Librairie.Domain.Constants;
using Librairie.Domain.Entities;
using Librairie.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IEmailService _email;
    private readonly ISmsService _sms;
    private readonly IConfiguration _config;
    private readonly ILogger<AccountController> _logger;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        IEmailService email,
        ISmsService sms,
        IConfiguration config,
        ILogger<AccountController> logger,
        IWebHostEnvironment env)
    {
        _users = users;
        _signIn = signIn;
        _email = email;
        _sms = sms;
        _config = config;
        _logger = logger;
        _env = env;
    }

    /// <summary>
    /// Verification:AutoConfirmPhone = true : cliquer sur le lien de l'e-mail valide aussi le téléphone
    /// (pratique en développement). En production, laisser false pour exiger le code SMS.
    /// </summary>
    private bool AutoConfirmPhone =>
        bool.TryParse(_config["Verification:AutoConfirmPhone"], out var value) && value;

    private bool SmtpEnabled =>
        bool.TryParse(_config["Smtp:Enabled"], out var value) && value;

    /// <summary>Sans vrai serveur SMTP, le lien est affiché dans le terminal (jamais en production).</summary>
    private void LogDevLink(string what, string? email, string link)
    {
        if (SmtpEnabled) return;
        _logger.LogWarning("[LIEN] {What} pour {Email} (Ctrl + clic pour ouvrir) :\n{Link}", what, email, link);
    }

    // ───────────── Inscription ─────────────

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var phone = NormalizePhone(model.PhoneNumber);
        if (await _users.Users.AnyAsync(u => u.PhoneNumber == phone))
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), "Ce numéro de téléphone est déjà utilisé.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = phone
        };

        var result = await _users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _users.AddToRoleAsync(user, Roles.Client);
        await SendEmailConfirmationAsync(user);

        return RedirectToAction(nameof(EmailConfirmationSent), new { email = user.Email });
    }

    // ───────────── Vérification e-mail ─────────────

    [HttpGet, AllowAnonymous]
    public IActionResult EmailConfirmationSent(string email) => View(model: email);

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(string email)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user is not null && !user.EmailConfirmed)
            await SendEmailConfirmationAsync(user);

        TempData["Info"] = "Si un compte existe pour cette adresse, un nouvel e-mail vient d'être envoyé.";
        return RedirectToAction(nameof(EmailConfirmationSent), new { email });
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? code)
    {
        if (userId is null || code is null) return RedirectToAction("Index", "Home");

        var user = await _users.FindByIdAsync(userId);
        if (user is null) return View("ConfirmEmailFailed");

        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
        catch (FormatException) { return View("ConfirmEmailFailed"); }

        var result = await _users.ConfirmEmailAsync(user, token);
        if (!result.Succeeded) return View("ConfirmEmailFailed");

        if (!user.PhoneNumberConfirmed)
        {
            if (AutoConfirmPhone)
            {
                user.PhoneNumberConfirmed = true;
                await _users.UpdateAsync(user);
                TempData["Success"] = "Compte vérifié. Vous pouvez vous connecter.";
                return RedirectToAction(nameof(Login));
            }

            await SendPhoneCodeAsync(user);
            TempData["Success"] = "E-mail confirmé ! Entrez maintenant le code reçu par SMS.";
            return RedirectToAction(nameof(VerifyPhone), new { email = user.Email });
        }

        TempData["Success"] = "Compte vérifié. Vous pouvez vous connecter.";
        return RedirectToAction(nameof(Login));
    }

    // ───────────── Raccourcis DÉVELOPPEMENT uniquement (désactivés en production ou avec un vrai SMTP) ─────────────

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> DevConfirm(string? email)
    {
        if (!_env.IsDevelopment() || SmtpEnabled || string.IsNullOrWhiteSpace(email)) return NotFound();

        var user = await _users.FindByEmailAsync(email.Trim());
        if (user is null) return NotFound();

        user.EmailConfirmed = true;
        if (AutoConfirmPhone) user.PhoneNumberConfirmed = true;
        await _users.UpdateAsync(user);

        if (!user.PhoneNumberConfirmed)
        {
            await SendPhoneCodeAsync(user);
            TempData["Success"] = "E-mail confirmé (mode développement). Entrez maintenant le code reçu par SMS.";
            return RedirectToAction(nameof(VerifyPhone), new { email = user.Email });
        }

        TempData["Success"] = "Compte vérifié. Vous pouvez vous connecter.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> DevReset(string? email)
    {
        if (!_env.IsDevelopment() || SmtpEnabled || string.IsNullOrWhiteSpace(email)) return NotFound();

        var user = await _users.FindByEmailAsync(email.Trim());
        if (user is null) return NotFound();

        var token = await _users.GeneratePasswordResetTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        return RedirectToAction(nameof(ResetPassword), new { email = user.Email, code });
    }

    // ───────────── Vérification téléphone (code SMS) ─────────────

    [HttpGet, AllowAnonymous]
    public IActionResult VerifyPhone(string email) => View(new VerifyPhoneViewModel { Email = email });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyPhone(VerifyPhoneViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        if (user is null || string.IsNullOrEmpty(user.PhoneNumber))
        {
            ModelState.AddModelError(string.Empty, "Demande invalide.");
            return View(model);
        }

        var result = await _users.ChangePhoneNumberAsync(user, user.PhoneNumber, model.Code);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Code), "Code invalide ou expiré.");
            return View(model);
        }

        TempData["Success"] = "Téléphone vérifié. Vous pouvez vous connecter.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendPhoneCode(string email)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user is not null && user.EmailConfirmed && !user.PhoneNumberConfirmed && !string.IsNullOrEmpty(user.PhoneNumber))
            await SendPhoneCodeAsync(user);

        TempData["Info"] = "Un nouveau code vient d'être envoyé par SMS.";
        return RedirectToAction(nameof(VerifyPhone), new { email });
    }

    // ───────────── Connexion / déconnexion ─────────────

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Identifiants invalides ou compte désactivé.");
            return View(model);
        }

        var result = await _signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return await RedirectAfterLoginAsync(user, returnUrl);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Trop de tentatives. Compte bloqué quelques minutes.");
            return View(model);
        }

        if (result.IsNotAllowed)
        {
            if (!user.EmailConfirmed)
            {
                await SendEmailConfirmationAsync(user);
                TempData["Info"] = "Votre e-mail n'est pas encore confirmé. Un nouveau lien vient d'être envoyé.";
                return RedirectToAction(nameof(EmailConfirmationSent), new { email = user.Email });
            }

            if (!user.PhoneNumberConfirmed)
            {
                await SendPhoneCodeAsync(user);
                TempData["Info"] = "Votre téléphone n'est pas encore vérifié. Un code vient d'être envoyé par SMS.";
                return RedirectToAction(nameof(VerifyPhone), new { email = user.Email });
            }
        }

        ModelState.AddModelError(string.Empty, "Identifiants invalides ou compte désactivé.");
        return View(model);
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ───────────── Mot de passe oublié ─────────────

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email.Trim());
        if (user is not null && user.EmailConfirmed && user.IsActive)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, code }, Request.Scheme)!;
            var shownLink = _env.IsDevelopment()
                ? Url.Action(nameof(DevReset), "Account", new { email = user.Email }, Request.Scheme)!
                : link;
            LogDevLink("Réinitialisation du mot de passe", user.Email, shownLink);

            await _email.SendAsync(user.Email!, "Réinitialisation de votre mot de passe",
                $"<p>Bonjour {WebUtility.HtmlEncode(user.FirstName)},</p>" +
                $"<p>Pour choisir un nouveau mot de passe, <a href=\"{WebUtility.HtmlEncode(link)}\">cliquez ici</a>.</p>" +
                "<p>Si vous n'êtes pas à l'origine de cette demande, ignorez ce message.</p>");
        }

        // Même réponse que le compte existe ou non (pas de fuite d'information).
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? code)
    {
        if (email is null || code is null) return RedirectToAction(nameof(Login));
        return View(new ResetPasswordViewModel { Email = email, Code = code });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        if (user is null) return View("ResetPasswordConfirmation");

        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Code)); }
        catch (FormatException)
        {
            ModelState.AddModelError(string.Empty, "Le lien est invalide ou a expiré.");
            return View(model);
        }

        var result = await _users.ResetPasswordAsync(user, token, model.Password);
        if (result.Succeeded) return View("ResetPasswordConfirmation");

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        return View(model);
    }

    // ───────────── Profil ─────────────

    [HttpGet, Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        return View(new ProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber ?? string.Empty
        });
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        model.Email = user.Email ?? string.Empty;
        if (!ModelState.IsValid) return View(model);

        var phone = NormalizePhone(model.PhoneNumber);
        var phoneChanged = phone != user.PhoneNumber;

        if (phoneChanged && await _users.Users.AnyAsync(u => u.PhoneNumber == phone && u.Id != user.Id))
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), "Ce numéro de téléphone est déjà utilisé.");
            return View(model);
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        await _users.UpdateAsync(user);

        if (phoneChanged)
        {
            // SetPhoneNumberAsync remet PhoneNumberConfirmed à false : le nouveau numéro doit être vérifié.
            await _users.SetPhoneNumberAsync(user, phone);
            await SendPhoneCodeAsync(user);
            await _signIn.SignOutAsync();
            TempData["Info"] = "Numéro modifié : entrez le code reçu par SMS pour le valider, puis reconnectez-vous.";
            return RedirectToAction(nameof(VerifyPhone), new { email = user.Email });
        }

        TempData["Success"] = "Profil mis à jour.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet, Authorize]
    public IActionResult ChangePassword() => View();

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Mot de passe modifié.";
        return RedirectToAction(nameof(Profile));
    }

    // ───────────── Méthodes privées ─────────────

    private static string NormalizePhone(string phone) => Regex.Replace(phone, @"\s+", string.Empty);

    private async Task SendEmailConfirmationAsync(ApplicationUser user)
    {
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code }, Request.Scheme)!;

        // En développement : lien COURT (le vrai lien est trop long pour être cliquable dans le terminal).
        var shownLink = _env.IsDevelopment()
            ? Url.Action(nameof(DevConfirm), "Account", new { email = user.Email }, Request.Scheme)!
            : link;
        LogDevLink("Confirmation de l'e-mail", user.Email, shownLink);

        await _email.SendAsync(user.Email!, "Confirmez votre adresse e-mail",
            $"<p>Bonjour {WebUtility.HtmlEncode(user.FirstName)},</p>" +
            $"<p>Bienvenue ! Pour activer votre compte, <a href=\"{WebUtility.HtmlEncode(link)}\">confirmez votre adresse e-mail</a>.</p>");
    }

    private async Task SendPhoneCodeAsync(ApplicationUser user)
    {
        var code = await _users.GenerateChangePhoneNumberTokenAsync(user, user.PhoneNumber!);
        await _sms.SendAsync(user.PhoneNumber!, $"Librairie : votre code de vérification est {code}");
    }

    private async Task<IActionResult> RedirectAfterLoginAsync(ApplicationUser user, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        var roles = await _users.GetRolesAsync(user);
        var area = roles.Contains(Roles.Admin) || roles.Contains(Roles.Employe) ? "Admin" : "Client";
        return RedirectToAction("Index", "Dashboard", new { area });
    }
}
