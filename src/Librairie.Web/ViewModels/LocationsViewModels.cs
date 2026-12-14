using Librairie.Domain.Entities;

namespace Librairie.Web.ViewModels;

// Données de la page admin « Suivi des locations »
public class LocationsAdminViewModel
{
    public StatutLocation? Statut { get; set; }
    public string? Query { get; set; }
    public List<Location> Locations { get; set; } = new();
}

// Textes et couleurs des statuts (Bootstrap). EN: status labels and badge colours.
public static class AffichageLocations
{
    public static string Libelle(StatutLocation s) => s switch
    {
        StatutLocation.Demandee => "Demandée",
        StatutLocation.Validee => "Validée (à retirer)",
        StatutLocation.EnCours => "En cours",
        StatutLocation.Retournee => "Retournée",
        StatutLocation.EnRetard => "En retard",
        _ => "Annulée"
    };

    public static string Badge(StatutLocation s) => s switch
    {
        StatutLocation.Demandee => "text-bg-primary",
        StatutLocation.Validee => "text-bg-warning",
        StatutLocation.EnCours => "text-bg-success",
        StatutLocation.EnRetard => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    // Les dates sont en UTC dans la base : on les convertit pour l'affichage.
    public static string Jour(DateTime? d) => d is null ? "—" : d.Value.ToLocalTime().ToString("dd/MM/yyyy");
}
