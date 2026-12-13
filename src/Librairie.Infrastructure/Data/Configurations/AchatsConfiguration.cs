using Librairie.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Librairie.Infrastructure.Data.Configurations;

public class CommandeConfiguration : IEntityTypeConfiguration<Commande>
{
    public void Configure(EntityTypeBuilder<Commande> e)
    {
        e.Property(c => c.Total).HasPrecision(10, 3);
        // On ne supprime pas l'historique des ventes avec un utilisateur.
        e.HasOne(c => c.Utilisateur).WithMany().HasForeignKey(c => c.UtilisateurId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LigneCommandeConfiguration : IEntityTypeConfiguration<LigneCommande>
{
    public void Configure(EntityTypeBuilder<LigneCommande> e)
    {
        e.Property(l => l.PrixUnitaire).HasPrecision(10, 3);
        e.Property(l => l.Titre).HasMaxLength(200);
    }
}

public class LignePanierConfiguration : IEntityTypeConfiguration<LignePanier>
{
    public void Configure(EntityTypeBuilder<LignePanier> e)
    {
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(l => new { l.UtilisateurId, l.LivreId, l.Format }).IsUnique();
    }
}
