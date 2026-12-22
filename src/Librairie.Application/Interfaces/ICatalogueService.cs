using Librairie.Domain.Entities;

namespace Librairie.Application.Interfaces;

/// <summary>Un livre proposé à la vente dans un format donné.</summary>
public record ArticleCatalogue(int LivreId, string Titre, string Auteur, FormatLivre Format, decimal Prix);

/// <summary>
/// Le seul point de contact entre les achats et le catalogue.
/// Implémentation : CatalogueService (module Catalogue).
/// </summary>
public interface ICatalogueService
{
    Task<IReadOnlyList<ArticleCatalogue>> ListerAsync();
    Task<ArticleCatalogue?> TrouverAsync(int livreId, FormatLivre format);
}
