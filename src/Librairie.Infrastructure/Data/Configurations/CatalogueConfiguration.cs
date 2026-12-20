using Librairie.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Librairie.Infrastructure.Data.Configurations;

public class AuteurConfiguration : IEntityTypeConfiguration<Auteur>
{
    public void Configure(EntityTypeBuilder<Auteur> e)
    {
        e.Property(a => a.Nom).HasMaxLength(120).IsRequired();
        e.Property(a => a.Biographie).HasMaxLength(2000);
        e.HasIndex(a => a.Nom);
    }
}

public class CategorieConfiguration : IEntityTypeConfiguration<Categorie>
{
    public void Configure(EntityTypeBuilder<Categorie> e)
    {
        e.Property(c => c.Nom).HasMaxLength(80).IsRequired();
        e.Property(c => c.Description).HasMaxLength(500);
        e.HasIndex(c => c.Nom).IsUnique();
    }
}

public class LivreConfiguration : IEntityTypeConfiguration<Livre>
{
    public void Configure(EntityTypeBuilder<Livre> e)
    {
        e.Property(l => l.Titre).HasMaxLength(200).IsRequired();
        e.Property(l => l.Isbn).HasMaxLength(20);
        e.Property(l => l.Description).HasMaxLength(4000);
        e.Property(l => l.Editeur).HasMaxLength(120);
        e.Property(l => l.Langue).HasMaxLength(40);
        e.Property(l => l.Couverture).HasMaxLength(200);
        e.Property(l => l.FichierNumerique).HasMaxLength(200);
        e.Property(l => l.PrixPapier).HasPrecision(10, 3);
        e.Property(l => l.PrixNumerique).HasPrecision(10, 3);
        // On ne supprime jamais un auteur / une catégorie qui a des livres.
        e.HasOne(l => l.Auteur).WithMany(a => a.Livres).HasForeignKey(l => l.AuteurId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(l => l.Categorie).WithMany(c => c.Livres).HasForeignKey(l => l.CategorieId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(l => l.Titre);
    }
}

public class ExemplaireConfiguration : IEntityTypeConfiguration<Exemplaire>
{
    public void Configure(EntityTypeBuilder<Exemplaire> e)
    {
        e.Property(x => x.Code).HasMaxLength(40).IsRequired();
        e.HasIndex(x => x.Code).IsUnique();
        e.HasOne(x => x.Livre).WithMany(l => l.Exemplaires).HasForeignKey(x => x.LivreId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class AvisConfiguration : IEntityTypeConfiguration<Avis>
{
    public void Configure(EntityTypeBuilder<Avis> e)
    {
        e.Property(a => a.Commentaire).HasMaxLength(1000);
        e.HasOne(a => a.Livre).WithMany(l => l.Avis).HasForeignKey(a => a.LivreId).OnDelete(DeleteBehavior.Cascade);
        // Un avis disparaît avec le compte de son auteur (pas de double chemin de cascade : Livre ne dépend pas de l'utilisateur).
        e.HasOne(a => a.Utilisateur).WithMany().HasForeignKey(a => a.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(a => new { a.LivreId, a.UtilisateurId }).IsUnique();
    }
}
