using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Factures.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Factures.Api.Tests;

/// <summary>Les journaux ne signalent en erreur que les vraies pannes.</summary>
[Collection(CollectionApi.Nom)]
public class JournauxTests(ApiDemarree api)
{
    /// <summary>Quitter une page annule ses requêtes : c'est normal.</summary>
    [Theory]
    [InlineData("Test")]
    [InlineData("Development")]
    public async Task Une_requete_annulee_n_est_ni_une_erreur_500_ni_une_erreur_dans_les_journaux(string environnement)
    {
        var journal = new Journal();
        using var http = await api.DemarrerAsync(environnement, async app =>
        {
            await app.Services.AppliquerMigrationsAsync();
            app.Services.GetRequiredService<ILoggerFactory>().AddProvider(journal);
        }, "--Logging:LogLevel:Default=Information", "--Logging:LogLevel:Microsoft.AspNetCore=Information",
           "--Logging:LogLevel:Microsoft.EntityFrameworkCore=Information", "--Logging:Console:LogLevel:Default=None");

        // Pendant la lecture d'un dépôt.
        api.LectureSansFin = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            using var abandon = new CancellationTokenSource();
            var depot = http.PostAsync("/api/factures", RoutesTests.Formulaire(RoutesTests.NouveauPdf()), abandon.Token);
            await api.LectureSansFin.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await abandon.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => depot);
        }
        finally
        {
            api.LectureSansFin = null;
        }

        // À des moments variés de la requête, base de données comprise.
        for (var i = 0; i < 60; i++)
        {
            using var abandon = new CancellationTokenSource(TimeSpan.FromMicroseconds(i * 100));
            try
            {
                await http.GetAsync("/api/factures", abandon.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        await journal.AttendreAsync(l => l.Texte.Contains("499"));
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/factures")).StatusCode);
        var erreurs = journal.Lignes.Where(l => l.Niveau >= LogLevel.Error || l.Texte.Contains(" - 500"))
            .Select(l => l.Texte).Distinct().ToList();
        Assert.True(erreurs.Count == 0, string.Join('\n', erreurs));
        Assert.Equal("[]", await http.GetStringAsync("/api/factures"));
    }

    [Fact]
    public async Task Un_refus_n_est_pas_une_erreur_mais_une_panne_de_la_base_l_est()
    {
        var journal = new Journal();
        // Sans migration, les tables n'existent pas : seule la liste touche à la base.
        using var http = await api.DemarrerAsync("Test", app =>
        {
            app.Services.GetRequiredService<ILoggerFactory>().AddProvider(journal);
            return Task.CompletedTask;
        }, "--Logging:LogLevel:Default=Information", "--Logging:LogLevel:Microsoft.AspNetCore=Warning",
           "--Logging:LogLevel:Microsoft.EntityFrameworkCore=None", 
           "--Logging:Console:LogLevel:Default=None");

        var refus = await http.PostAsync("/api/factures", RoutesTests.Formulaire([.. "pas un pdf"u8]));
        Assert.Equal(HttpStatusCode.BadRequest, refus.StatusCode);
        Assert.DoesNotContain(journal.Lignes, l => l.Niveau >= LogLevel.Error);

        await http.GetAsync("/api/factures");
        Assert.Single(journal.Lignes, l => l.Niveau >= LogLevel.Error && l.Texte.Contains("PostgresException"));
    }

    private sealed class Journal : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Niveau, string Texte)> Lignes { get; } = [];

        public async Task AttendreAsync(Func<(LogLevel Niveau, string Texte), bool> condition)
        {
            for (var i = 0; i < 100 && !Lignes.Any(condition); i++)
            {
                await Task.Delay(50);
            }
            Assert.Contains(Lignes, l => condition(l));
        }

        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel niveau, EventId id, TState state, Exception? e, Func<TState, Exception?, string> texte) =>
            Lignes.Enqueue((niveau, $"{id.Name} {texte(state, e)} {e?.GetType().Name}"));

        public void Dispose()
        {
        }
    }
}
