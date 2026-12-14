using Librairie.Application.Interfaces;
using Librairie.Domain.Entities;

namespace Librairie.Infrastructure.Services;

/// <summary>PROVISOIRE : mêmes ids que CatalogueProvisoire. À remplacer par le vrai catalogue.</summary>
public class CatalogueLocationProvisoire : ICatalogueLocation
{
    private static readonly ArticleLocation[] Articles =
    {
        new(1, "Le Jardin des sables", "N. Haddad", FormatLivre.Papier, 3),
        new(1, "Le Jardin des sables", "N. Haddad", FormatLivre.Numerique, 0),
        new(2, "Apprendre C# pas à pas", "S. Martin", FormatLivre.Papier, 2),
        new(2, "Apprendre C# pas à pas", "S. Martin", FormatLivre.Numerique, 0),
        new(3, "Les Nuits de Carthage", "L. Ferjani", FormatLivre.Papier, 1),   // 1 seul : pour tester l'attente
    };

    public Task<IReadOnlyList<ArticleLocation>> ListerAsync() =>
        Task.FromResult<IReadOnlyList<ArticleLocation>>(Articles);

    public Task<ArticleLocation?> TrouverAsync(int livreId, FormatLivre format) =>
        Task.FromResult(Articles.FirstOrDefault(a => a.LivreId == livreId && a.Format == format));
}
