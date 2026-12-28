using Factures.Application.CasUsage;
using Factures.Application.Dtos;
using Factures.Application;
using Factures.Application.Interfaces;

namespace Factures.Api.Demo;

/// <summary>
/// Joue un premier dépôt dès le réveil, dans un espace effacé aussitôt : sur le petit processeur de l'offre
/// gratuite, le tout premier dépôt est très lent, et le visiteur n'a pas à l'attendre.
/// </summary>
public sealed class EchauffementDemo(IServiceScopeFactory portees, ILogger<EchauffementDemo> journal) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await using var portee = portees.CreateAsyncScope();
            var services = portee.ServiceProvider;
            await services.GetRequiredService<OuvrirDemo>().OuvrirAsync(jeton: null, ct);
            try
            {
                await DeposerAsync(services.GetRequiredService<DeposerExemple>(), ct);
            }
            finally
            {
                await services.GetRequiredService<IEspacesDemo>()
                    .SupprimerAsync(services.GetRequiredService<IEspaceCourant>().Id, CancellationToken.None);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Sans conséquence : le premier dépôt sera seulement plus lent.
            journal.LogWarning("La préparation de la démo a échoué ({Message}).", e.Message);
        }
    }

    private static async Task DeposerAsync(DeposerExemple deposer, CancellationToken ct)
    {
        for (var essai = 1; ; essai++)
        {
            try
            {
                await deposer.ExecuterAsync(ExempleDemo.Correcte, ct);
                return;
            }
            catch (LectureIndisponibleException) when (essai < 5)
            {
                // Lecture.Api démarre en même temps et n'est peut-être pas encore prête.
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }
}
