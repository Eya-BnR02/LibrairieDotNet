namespace Librairie.Web.ViewModels;

public class DashboardViewModel
{
    public int TotalUsers { get; set; }
    public int Clients { get; set; }
    public int Employes { get; set; }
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
