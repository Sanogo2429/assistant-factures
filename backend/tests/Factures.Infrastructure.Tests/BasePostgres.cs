using Factures.Application.CasUsage;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Domain;
using Factures.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Factures.Infrastructure.Tests;

/// <summary>
/// Vraie base PostgreSQL, créée par les migrations pour ce lancement puis supprimée.
/// Demande « docker compose up -d postgres ». Les identifiants viennent de .env.
/// </summary>
public sealed class BasePostgres : IAsyncLifetime
{
    private readonly string _nomBase = $"factures_test_{Guid.NewGuid():N}";
    private ServiceProvider _services = null!;

    public string DossierDocuments { get; } = Path.Combine(Path.GetTempPath(), $"factures-test-{Guid.NewGuid():N}");
    internal FausseLecture Lecture { get; } = new();

    public async Task InitializeAsync()
    {
        var chaine = new NpgsqlConnectionStringBuilder
        {
            // Pas « localhost » : Windows l'essaie d'abord en IPv6, ce qui ralentit chaque connexion.
            Host = "127.0.0.1",
            Port = int.Parse(Variable("POSTGRES_PORT")),
            Username = Variable("POSTGRES_USER"),
            Password = Variable("POSTGRES_PASSWORD"),
            Database = _nomBase,
            Timeout = 5
        }.ConnectionString;

        _services = new ServiceCollection()
            .AjouterInfrastructure(chaine, DossierDocuments)
            .AddSingleton<ILectureClient>(Lecture)
            .AddSingleton(TimeProvider.System)
            .AddScoped<ControleurFactures>()
            .AddScoped<DeposerFacture>()
            .AddScoped<CorrigerFacture>()
            .AddScoped<ValiderFacture>()
            .AddScoped<RejeterFacture>()
            .AddScoped<ConsulterFactures>()
            .AddScoped<ImporterBonsCommande>()
            .BuildServiceProvider(validateScopes: true);

        await ExecuterAsync<FacturesDbContext>(db => db.Database.MigrateAsync());
    }

    public async Task DisposeAsync()
    {
        await ExecuterAsync<FacturesDbContext>(db => db.Database.EnsureDeletedAsync());
        await _services.DisposeAsync();
        if (Directory.Exists(DossierDocuments))
        {
            Directory.Delete(DossierDocuments, recursive: true);
        }
    }

    /// <summary>Une requête d'utilisateur : son propre DbContext, sans rien en mémoire des précédentes.</summary>
    public AsyncServiceScope NouvelleRequete() => _services.CreateAsyncScope();

    public async Task ExecuterAsync<T>(Func<T, Task> action) where T : notnull
    {
        await using var requete = NouvelleRequete();
        await action(requete.ServiceProvider.GetRequiredService<T>());
    }

    public async Task<TResultat> ExecuterAsync<T, TResultat>(Func<T, Task<TResultat>> action) where T : notnull
    {
        await using var requete = NouvelleRequete();
        return await action(requete.ServiceProvider.GetRequiredService<T>());
    }

    private static string Variable(string nom)
    {
        if (Environment.GetEnvironmentVariable(nom) is { Length: > 0 } valeur)
        {
            return valeur;
        }

        for (var dossier = new DirectoryInfo(AppContext.BaseDirectory); dossier is not null; dossier = dossier.Parent)
        {
            var fichier = Path.Combine(dossier.FullName, ".env");
            if (File.Exists(fichier)
                && File.ReadLines(fichier).FirstOrDefault(l => l.StartsWith(nom + "=")) is { } ligne)
            {
                return ligne[(nom.Length + 1)..].Trim();
            }
        }
        throw new InvalidOperationException($"{nom} est introuvable : créez .env à partir de .env.example.");
    }
}

[CollectionDefinition(Nom)]
public sealed class CollectionPostgres : ICollectionFixture<BasePostgres>
{
    public const string Nom = "PostgreSQL";
}

internal sealed class FausseLecture : ILectureClient
{
    public DonneesFacture Donnees { get; set; } = new();

    public Task<DonneesFacture> LireAsync(byte[] contenu, string typeContenu, CancellationToken ct) =>
        Task.FromResult(Donnees);
}
