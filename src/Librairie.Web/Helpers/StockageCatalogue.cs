using System.Text;

namespace Librairie.Web.Helpers;

/// <summary>
/// Enregistrement des fichiers du catalogue.
/// Couvertures : wwwroot/uploads/couvertures (publiques). Livres numériques PDF : App_Data/numerique (jamais publics).
/// </summary>
public static class StockageCatalogue
{
    public const long TailleMaxCouverture = 2 * 1024 * 1024;
    public const long TaillePdfMax = 50 * 1024 * 1024;

    public static string DossierCouvertures(IWebHostEnvironment env) =>
        Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "uploads", "couvertures");

    public static string DossierNumerique(IWebHostEnvironment env) =>
        Path.Combine(env.ContentRootPath, "App_Data", "numerique");

    /// <summary>Chemin complet d'un fichier du dossier. Path.GetFileName empêche de sortir du dossier (../).</summary>
    public static string Chemin(string dossier, string nom) => Path.Combine(dossier, Path.GetFileName(nom));

    public static async Task<(string? Nom, string? Erreur)> EnregistrerCouvertureAsync(IFormFile fichier, IWebHostEnvironment env)
    {
        if (fichier.Length == 0) return (null, null);
        if (fichier.Length > TailleMaxCouverture) return (null, "La couverture dépasse 2 Mo.");

        var ext = Path.GetExtension(fichier.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return (null, "Couverture : formats acceptés JPG, PNG ou WebP.");

        // On vérifie le contenu réel, pas seulement l'extension.
        var entete = new byte[12];
        await using (var lecture = fichier.OpenReadStream())
            await lecture.ReadExactlyAsync(entete, 0, (int)Math.Min(12, fichier.Length));
        var ok = ext switch
        {
            ".jpg" or ".jpeg" => entete[0] == 0xFF && entete[1] == 0xD8,
            ".png" => entete[0] == 0x89 && entete[1] == 0x50 && entete[2] == 0x4E && entete[3] == 0x47,
            _ => Encoding.ASCII.GetString(entete, 0, 4) == "RIFF" && Encoding.ASCII.GetString(entete, 8, 4) == "WEBP"
        };
        if (!ok) return (null, "Le fichier de couverture n'est pas une image valide.");

        return (await SauverAsync(fichier, DossierCouvertures(env), ext), null);
    }

    public static async Task<(string? Nom, string? Erreur)> EnregistrerPdfAsync(IFormFile fichier, IWebHostEnvironment env)
    {
        if (fichier.Length == 0) return (null, null);
        if (fichier.Length > TaillePdfMax) return (null, "Le fichier PDF dépasse 50 Mo.");
        if (Path.GetExtension(fichier.FileName).ToLowerInvariant() != ".pdf")
            return (null, "Le livre numérique doit être un fichier PDF.");

        var entete = new byte[5];
        await using (var lecture = fichier.OpenReadStream())
            await lecture.ReadExactlyAsync(entete, 0, (int)Math.Min(5, fichier.Length));
        if (Encoding.ASCII.GetString(entete) != "%PDF-")
            return (null, "Le fichier n'est pas un PDF valide.");

        return (await SauverAsync(fichier, DossierNumerique(env), ".pdf"), null);
    }

    private static async Task<string> SauverAsync(IFormFile fichier, string dossier, string ext)
    {
        Directory.CreateDirectory(dossier);
        var nom = Guid.NewGuid().ToString("N") + ext;   // nom aléatoire : jamais celui du visiteur
        await using var sortie = File.Create(Path.Combine(dossier, nom));
        await fichier.CopyToAsync(sortie);
        return nom;
    }

    public static void Supprimer(string dossier, string? nom)
    {
        if (string.IsNullOrWhiteSpace(nom)) return;
        try { File.Delete(Chemin(dossier, nom)); } catch (IOException) { /* fichier absent ou utilisé : sans gravité */ }
    }
}
