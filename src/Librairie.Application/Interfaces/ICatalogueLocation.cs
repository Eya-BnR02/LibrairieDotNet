using Librairie.Domain.Entities;

namespace Librairie.Application.Interfaces;

/// <summary>Un livre louable. NbExemplaires = stock total (ignoré pour le numérique).</summary>
public record ArticleLocation(int LivreId, string Titre, string Auteur, FormatLivre Format, int NbExemplaires);

/// <summary>
/// Seul point de contact entre les locations et le catalogue (Sharaf).
/// EN: the only link with the catalogue module; replace the implementation when it is ready.
/// </summary>
public interface ICatalogueLocation
{
    Task<IReadOnlyList<ArticleLocation>> ListerAsync();
    Task<ArticleLocation?> TrouverAsync(int livreId, FormatLivre format);
}
