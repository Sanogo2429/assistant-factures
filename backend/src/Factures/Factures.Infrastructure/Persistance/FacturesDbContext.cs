using Factures.Application.Interfaces;
using Factures.Domain;
using Factures.Infrastructure.Demo;
using Microsoft.EntityFrameworkCore;

namespace Factures.Infrastructure.Persistance;

public sealed class FacturesDbContext(DbContextOptions<FacturesDbContext> options, IEspaceCourant espace)
    : DbContext(options)
{
    /// <summary>Colonne ajoutée ici, et non dans le domaine : les règles métier ignorent les espaces.</summary>
    internal const string EspaceId = "EspaceId";

    // Relu à chaque requête SQL par les filtres ci-dessous.
    private Guid IdEspace => espace.Id;

    public DbSet<Facture> Factures => Set<Facture>();
    public DbSet<BonCommande> BonsCommande => Set<BonCommande>();
    internal DbSet<EspaceEnregistre> Espaces => Set<EspaceEnregistre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FacturesDbContext).Assembly);

        // Toute lecture est limitée à l'espace courant, sans que les repositories aient à y penser.
        modelBuilder.Entity<Facture>().HasQueryFilter(f => EF.Property<Guid>(f, EspaceId) == IdEspace);
        modelBuilder.Entity<BonCommande>().HasQueryFilter(b => EF.Property<Guid>(b, EspaceId) == IdEspace);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        foreach (var ajout in ChangeTracker.Entries()
                     .Where(e => e.State == EntityState.Added && e.Entity is Facture or BonCommande))
        {
            ajout.Property(EspaceId).CurrentValue = IdEspace;
        }
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }
}
