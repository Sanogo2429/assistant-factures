using Factures.Application.Interfaces;

namespace Factures.Api.Demo;

/// <summary>Efface les espaces de plus de 24 heures, au démarrage puis toutes les heures.</summary>
public sealed class PurgeDemo(IServiceScopeFactory portees, ILogger<PurgeDemo> journal) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var minuterie = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                await using var portee = portees.CreateAsyncScope();
                await portee.ServiceProvider.GetRequiredService<IEspacesDemo>().PurgerAsync(ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                journal.LogError(e, "La purge de la démo a échoué. Elle sera refaite dans une heure.");
            }
        }
        while (await minuterie.WaitForNextTickAsync(ct));
    }
}
