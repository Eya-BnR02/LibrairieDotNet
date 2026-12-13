using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;

namespace Librairie.Infrastructure.Services;

/// <summary>PROVISOIRE : livres fictifs pour tester les achats. À remplacer par le module Catalogue.</summary>
public class CatalogueProvisoire : ICatalogueService
{
    private static readonly ArticleCatalogue[] Articles =
    {
        new(1, "Le Jardin des sables", "N. Haddad", FormatLivre.Papier, 24.500m),
        new(1, "Le Jardin des sables", "N. Haddad", FormatLivre.Numerique, 12.000m),
        new(2, "Apprendre C# pas à pas", "S. Martin", FormatLivre.Papier, 48.000m),
        new(2, "Apprendre C# pas à pas", "S. Martin", FormatLivre.Numerique, 29.900m),
        new(3, "Les Nuits de Carthage", "L. Ferjani", FormatLivre.Papier, 19.750m),
    };

    public Task<IReadOnlyList<ArticleCatalogue>> ListerAsync() =>
        Task.FromResult<IReadOnlyList<ArticleCatalogue>>(Articles);

    public Task<ArticleCatalogue?> TrouverAsync(int livreId, FormatLivre format) =>
        Task.FromResult(Articles.FirstOrDefault(a => a.LivreId == livreId && a.Format == format));
}
