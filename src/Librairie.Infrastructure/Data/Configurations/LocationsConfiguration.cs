using Librairie.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Librairie.Infrastructure.Data.Configurations;

// Configuration EF Core de la table Locations (appliquée automatiquement par AppDbContext).
public class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> e)
    {
        e.Property(l => l.Titre).HasMaxLength(200);
        e.Property(l => l.Penalite).HasPrecision(10, 3);   // 3 décimales : dinar tunisien
        e.Property(l => l.Version).IsRowVersion();         // contrôle de concurrence
        // On garde l'historique : impossible de supprimer un utilisateur qui a des locations.
        e.HasOne(l => l.Utilisateur).WithMany().HasForeignKey(l => l.UtilisateurId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AttenteLivreConfiguration : IEntityTypeConfiguration<AttenteLivre>
{
    public void Configure(EntityTypeBuilder<AttenteLivre> e)
    {
        e.Property(a => a.Titre).HasMaxLength(200);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        // Un client ne peut être inscrit qu'une fois par livre.
        e.HasIndex(a => new { a.UtilisateurId, a.LivreId }).IsUnique();
    }
}
