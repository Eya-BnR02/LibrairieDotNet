using Librairie.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Librairie.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Chaque module ajoute ses DbSet ici (une ligne par entité) :
    // Catalogue
    public DbSet<Auteur> Auteurs => Set<Auteur>();
    public DbSet<Categorie> Categories => Set<Categorie>();
    public DbSet<Livre> Livres => Set<Livre>();
    public DbSet<Exemplaire> Exemplaires => Set<Exemplaire>();
    public DbSet<Avis> Avis => Set<Avis>();
    // Locations
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<AttenteLivre> AttentesLivres => Set<AttenteLivre>();
    // Achats
    public DbSet<Commande> Commandes => Set<Commande>();
    public DbSet<LigneCommande> LignesCommande => Set<LigneCommande>();
    public DbSet<LignePanier> LignesPanier => Set<LignePanier>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FirstName).HasMaxLength(60);
            e.Property(u => u.LastName).HasMaxLength(60);
        });

        // Les configurations de chaque module :
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
