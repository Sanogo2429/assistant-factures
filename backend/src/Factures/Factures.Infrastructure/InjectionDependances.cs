using Factures.Application.Interfaces;
using Factures.Infrastructure.Demo;
using Factures.Infrastructure.Persistance;
using Factures.Infrastructure.Stockage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Factures.Infrastructure;

public static class InjectionDependances
{
    /// <summary>Le client HTTP de lecture est enregistré dans Factures.Api, qui dispose de AddHttpClient.</summary>
    public static IServiceCollection AjouterInfrastructure(
        this IServiceCollection services, string chaineConnexion, string dossierDocuments)
    {
        services.AddDbContext<FacturesDbContext>(options => options
            .UseNpgsql(chaineConnexion)
            // EF Core écrit « erreur » même si c'est le navigateur qui a annulé pendant la connexion.
            // Une vraie panne reste dans les journaux : Factures.Api y écrit l'exception.
            .ConfigureWarnings(w => w.Log((RelationalEventId.ConnectionError, LogLevel.Debug))));
        services.AddScoped<IFactureRepository, FactureRepository>();
        services.AddScoped<IBonCommandeRepository, BonCommandeRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IEspaceCourant>(_ => new EspaceCourant(obligatoire: false));
        services.AddSingleton<IStockageDocuments>(new StockageDisque(dossierDocuments));
        return services;
    }

    /// <summary>À appeler ensuite, en démo seulement : un espace par visiteur, et aucun fichier écrit sur le disque.</summary>
    public static IServiceCollection AjouterDemo(this IServiceCollection services, string dossierExemples)
    {
        var exemples = new ExemplesDemo(dossierExemples);
        services.AddScoped<IEspacesDemo, EspacesDemo>();
        services.AddSingleton<IExemplesDemo>(exemples);
        services.Replace(ServiceDescriptor.Scoped<IEspaceCourant>(_ => new EspaceCourant(obligatoire: true)));
        services.Replace(ServiceDescriptor.Singleton<IStockageDocuments>(exemples));
        return services;
    }

    /// <summary>Crée ou met à jour les tables.</summary>
    public static async Task AppliquerMigrationsAsync(this IServiceProvider services)
    {
        await using var portee = services.CreateAsyncScope();
        await portee.ServiceProvider.GetRequiredService<FacturesDbContext>().Database.MigrateAsync();
    }
}
