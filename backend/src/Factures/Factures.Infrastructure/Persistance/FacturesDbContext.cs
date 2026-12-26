using Factures.Domain;
using Microsoft.EntityFrameworkCore;

namespace Factures.Infrastructure.Persistance;

public sealed class FacturesDbContext(DbContextOptions<FacturesDbContext> options) : DbContext(options)
{
    public DbSet<Facture> Factures => Set<Facture>();
    public DbSet<BonCommande> BonsCommande => Set<BonCommande>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FacturesDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
}
