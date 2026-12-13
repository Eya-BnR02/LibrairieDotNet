using Microsoft.AspNetCore.Identity;

namespace Librairie.Domain.Entities;

/// <summary>Utilisateur de l'application (admin, employé ou client).</summary>
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Un compte désactivé par l'admin ne peut plus se connecter.</summary>
    public bool IsActive { get; set; } = true;

    public string FullName => $"{FirstName} {LastName}".Trim();
}
