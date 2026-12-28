using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Factures.Infrastructure.Persistance;

/// <summary>
/// Utilisée seulement par « dotnet ef » pour écrire les migrations. Aucune connexion n'est ouverte :
/// il n'y a donc ni adresse ni mot de passe ici.
/// </summary>
internal sealed class FacturesDbContextFactory : IDesignTimeDbContextFactory<FacturesDbContext>
{
    public FacturesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<FacturesDbContext>().UseNpgsql().Options,
            new EspaceCourant(obligatoire: false));
}
