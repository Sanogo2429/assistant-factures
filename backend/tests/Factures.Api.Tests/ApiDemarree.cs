using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Factures.Api.Configuration;
using Factures.Infrastructure;
using Factures.Infrastructure.Persistance;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Factures.Api.Tests;

/// <summary>
/// La vraie API sur un port libre, avec le vrai PostgreSQL (base temporaire, supprimée à la fin)
/// et un faux service de lecture joint par HTTP. Demande « docker compose up -d postgres ».
/// </summary>
public sealed class ApiDemarree : IAsyncLifetime
{
    private static readonly string DossierApi = TrouverDossierApi();
    private readonly string _documents = Path.Combine(Path.GetTempPath(), $"api-test-{Guid.NewGuid():N}");
    private readonly List<WebApplication> _apis = [];
    private WebApplication _lecture = null!;

    public HttpClient Client { get; private set; } = null!;
    public JsonObject ReponseLecture { get; set; } = [];
    public bool LectureEnPanne { get; set; }

    /// <summary>Si présent, la lecture annonce son début puis attend que l'appelant abandonne.</summary>
    public TaskCompletionSource? LectureSansFin { get; set; }
    public string DossierDocuments => _documents;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _lecture = builder.Build();
        _lecture.Urls.Add("http://127.0.0.1:0");
        _lecture.MapPost("/lectures", async (CancellationToken ct) =>
        {
            if (LectureSansFin is { } debut)
            {
                debut.SetResult();
                await Task.Delay(TimeSpan.FromSeconds(30), ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
            return LectureEnPanne
                ? Results.Text("System.Exception: secret technique", statusCode: 500)
                : Results.Json(ReponseLecture);
        });
        await _lecture.StartAsync();

        Client = await DemarrerAsync("Test", api => api.Services.AppliquerMigrationsAsync());
    }

    /// <summary>Démarre une API de plus, avec sa propre base.</summary>
    public async Task<HttpClient> DemarrerAsync(string environnement, Func<WebApplication, Task> preparer, params string[] options)
    {
        var env = FichierEnv.Lire(AppContext.BaseDirectory);
        string Variable(string nom) => Environment.GetEnvironmentVariable(nom) ?? env.GetValueOrDefault(nom)
            ?? throw new InvalidOperationException($"{nom} est introuvable : créez .env à partir de .env.example.");

        var api = Program.Construire(
        [
            $"--environment={environnement}",
            $"--contentRoot={DossierApi}",
            "--urls=http://127.0.0.1:0",
            "--Logging:LogLevel:Default=None",
            "--Logging:LogLevel:Microsoft.AspNetCore=None",
            "--Logging:LogLevel:Microsoft.EntityFrameworkCore=None",
            "--POSTGRES_HOST=127.0.0.1",
            $"--POSTGRES_PORT={Variable("POSTGRES_PORT")}",
            $"--POSTGRES_USER={Variable("POSTGRES_USER")}",
            $"--POSTGRES_PASSWORD={Variable("POSTGRES_PASSWORD")}",
            $"--POSTGRES_DB=api_test_{Guid.NewGuid():N}",
            $"--Lecture:Url={_lecture.Urls.Single()}",
            $"--Documents:Dossier={_documents}",
            .. options
        ]);
        _apis.Add(api);
        await preparer(api);
        await api.StartAsync();
        return new HttpClient { BaseAddress = new Uri(api.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        foreach (var api in _apis)
        {
            await using (var portee = api.Services.CreateAsyncScope())
            {
                await portee.ServiceProvider.GetRequiredService<FacturesDbContext>().Database.EnsureDeletedAsync();
            }
            await api.DisposeAsync();
        }
        await _lecture.DisposeAsync();
        if (Directory.Exists(_documents))
        {
            Directory.Delete(_documents, recursive: true);
        }
    }

    private static string TrouverDossierApi()
    {
        for (var dossier = new DirectoryInfo(AppContext.BaseDirectory); dossier is not null; dossier = dossier.Parent)
        {
            var candidat = Path.Combine(dossier.FullName, "src", "Factures", "Factures.Api");
            if (Directory.Exists(candidat))
            {
                return candidat;
            }
        }
        throw new InvalidOperationException("Dossier de Factures.Api introuvable.");
    }
}

[CollectionDefinition(Nom)]
public sealed class CollectionApi : ICollectionFixture<ApiDemarree>
{
    public const string Nom = "API";
}
