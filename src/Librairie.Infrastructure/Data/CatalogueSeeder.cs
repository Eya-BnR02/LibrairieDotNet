using System.Text;
using Librairie.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Infrastructure.Data;

/// <summary>Livres de démonstration (développement seulement, si le catalogue est vide).</summary>
public static class CatalogueSeeder
{
    public static async Task SeedAsync(AppDbContext db, string contentRoot)
    {
        if (await db.Livres.AnyAsync()) return;

        var romans = new Categorie { Nom = "Romans", Description = "Fiction et littérature." };
        var info = new Categorie { Nom = "Informatique", Description = "Programmation et technologies." };
        var histoire = new Categorie { Nom = "Histoire", Description = "Histoire et civilisations." };
        var haddad = new Auteur { Nom = "N. Haddad", Biographie = "Romancière tunisienne, auteure de récits sur le désert et la mémoire." };
        var martin = new Auteur { Nom = "S. Martin", Biographie = "Ingénieur et formateur en développement logiciel." };
        var ferjani = new Auteur { Nom = "L. Ferjani", Biographie = "Historien, spécialiste de la Carthage antique." };
        db.AddRange(romans, info, histoire, haddad, martin, ferjani);
        await db.SaveChangesAsync();

        var dossier = Path.Combine(contentRoot, "App_Data", "numerique");
        Directory.CreateDirectory(dossier);

        // Même ordre que les anciens livres provisoires : les ids 1, 2, 3 restent valables pour les commandes/locations existantes.
        var livres = new[]
        {
            (Livre: new Livre { Titre = "Le Jardin des sables", Auteur = haddad, Categorie = romans, Isbn = "9789938000011",
                Editeur = "Éditions du Sud", AnneePublication = 2019, NbPages = 248, Langue = "Français",
                Description = "Dans une oasis oubliée, une jeune femme découvre un jardin enfoui sous le sable et les secrets de sa famille.",
                PrixPapier = 24.500m, PrixNumerique = 12.000m }, Exemplaires: 3, Num: true),
            (Livre: new Livre { Titre = "Apprendre C# pas à pas", Auteur = martin, Categorie = info, Isbn = "9789938000028",
                Editeur = "TechPress", AnneePublication = 2023, NbPages = 412, Langue = "Français",
                Description = "Un guide progressif pour maîtriser C# et .NET : syntaxe, objets, LINQ et applications web.",
                PrixPapier = 48.000m, PrixNumerique = 29.900m }, Exemplaires: 2, Num: true),
            (Livre: new Livre { Titre = "Les Nuits de Carthage", Auteur = ferjani, Categorie = histoire, Isbn = "9789938000035",
                Editeur = "Éditions Byrsa", AnneePublication = 2016, NbPages = 320, Langue = "Français",
                Description = "Une plongée dans la vie quotidienne et les intrigues de la Carthage antique.",
                PrixPapier = 19.750m }, Exemplaires: 1, Num: false),
        };

        foreach (var (livre, nb, num) in livres)
        {
            if (num)
            {
                var nom = $"demo-{livre.Isbn}.pdf";
                await File.WriteAllBytesAsync(Path.Combine(dossier, nom), PdfDemo(livre.Titre, livre.Auteur!.Nom));
                livre.FichierNumerique = nom;
                livre.LouableNumerique = true;
            }
            db.Livres.Add(livre);
            await db.SaveChangesAsync();   // un par un : les ids suivent l'ordre

            for (var i = 1; i <= nb; i++)
                db.Exemplaires.Add(new Exemplaire { LivreId = livre.Id, Code = $"LIV-{livre.Id:D4}-{i:D2}" });
            await db.SaveChangesAsync();
        }
    }

    // PDF d'une page, écrit à la main : aucun paquet nécessaire.
    private static byte[] PdfDemo(string titre, string auteur)
    {
        static string Esc(string s) => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        var texte = new StringBuilder($"BT /F1 22 Tf 72 740 Td ({Esc(titre)}) Tj /F1 13 Tf 0 -28 Td ({Esc(auteur)}) Tj");
        foreach (var ligne in new[]
        {
            "", "Extrait de démonstration du livre numérique.",
            "Ce fichier est servi uniquement aux clients qui ont acheté",
            "ou qui louent encore ce livre, ainsi qu'au personnel."
        })
            texte.Append($" 0 -22 Td ({Esc(ligne)}) Tj");
        texte.Append(" ET");

        var objets = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            $"<< /Length {texte.Length} >>\nstream\n{texte}\nendstream"
        };

        var sb = new StringBuilder("%PDF-1.4\n");
        var positions = new int[objets.Length];
        for (var i = 0; i < objets.Length; i++)
        {
            positions[i] = sb.Length;
            sb.Append($"{i + 1} 0 obj\n{objets[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append($"xref\n0 {objets.Length + 1}\n0000000000 65535 f \n");
        foreach (var p in positions) sb.Append($"{p:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objets.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");

        // Latin1 : un caractère = un octet, donc les positions du xref restent exactes.
        return Encoding.Latin1.GetBytes(sb.ToString());
    }
}
