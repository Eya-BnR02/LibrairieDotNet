namespace Librairie.Domain.Constants;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Employe = "Employe";
    public const string Client = "Client";

    /// <summary>Pour [Authorize(Roles = Roles.AdminOuEmploye)].</summary>
    public const string AdminOuEmploye = Admin + "," + Employe;

    public static readonly string[] All = { Admin, Employe, Client };
}
