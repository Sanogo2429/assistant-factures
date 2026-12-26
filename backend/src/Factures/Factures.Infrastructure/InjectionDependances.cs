using Factures.Application.Interfaces;
using Factures.Infrastructure.Persistance;
using Factures.Infrastructure.Stockage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Factures.Infrastructure;

public static class InjectionDependances
{
    /// <summary>Le client HTTP de lecture est enregistré dans Factures.Api, qui dispose de AddHttpClient.</summary>
    public static IServiceCollection AjouterInfrastructure(
        this IServiceCollection services, string chaineConnexion, string dossierDocuments)
    {
        services.AddDbContext<FacturesDbContext>(options => options.UseNpgsql(chaineConnexion));
        services.AddScoped<IFactureRepository, FactureRepository>();
        services.AddScoped<IBonCommandeRepository, BonCommandeRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IStockageDocuments>(new StockageDisque(dossierDocuments));
        return services;
    }

    /// <summary>Crée ou met à jour les tables.</summary>
    public static async Task AppliquerMigrationsAsync(this IServiceProvider services)
    {
        await using var portee = services.CreateAsyncScope();
        await portee.ServiceProvider.GetRequiredService<FacturesDbContext>().Database.MigrateAsync();
    }
}
