namespace Librairie.Web.ViewModels;

public class DashboardViewModel
{
    public int TotalUsers { get; set; }
    public int Clients { get; set; }
    public int Employes { get; set; }

    // Catalogue
    public int LivresActifs { get; set; }
    public int ExemplairesLouables { get; set; }
    public int NbAvis { get; set; }

    // Locations
    public int LocationsADemander { get; set; }     // demandes à valider
    public int LocationsARetirer { get; set; }      // validées, en attente du retrait au magasin
    public int LocationsEnCours { get; set; }
    public int LocationsEnRetard { get; set; }

    // Achats
    public int CommandesATraiter { get; set; }      // payées / prêtes à retirer
}

// Petit tableau de bord du client (page « Mon espace »).
public class ClientDashboardViewModel
{
    public int LocationsEnCours { get; set; }
    public int LocationsEnAttente { get; set; }     // demandées ou validées, pas encore retirées
    public int Commandes { get; set; }
    public int LivresNumeriques { get; set; }       // lisibles en ligne (achetés ou loués)
    public decimal PenaliteDue { get; set; }
}

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool PhoneConfirmed { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UsersIndexViewModel
{
    public string? Query { get; set; }
    public string CurrentUserId { get; set; } = string.Empty;
    public List<UserListItemViewModel> Users { get; set; } = new();
}
