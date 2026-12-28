using Factures.Api.Erreurs;
using Factures.Application.Interfaces;

namespace Factures.Api.Demo;

/// <summary>
/// En démo, rattache chaque requête à l'espace du visiteur. Sans espace valable, seules les deux adresses
/// qui en créent un répondent : une route ajoutée plus tard est donc protégée d'office.
/// </summary>
public sealed class EspaceDemoMiddleware(RequestDelegate suivant, LimitesDemo limites)
{
    private static readonly PathString[] Ouvertures = ["/api/demo/espace", "/api/demo/recommencer"];

    public async Task InvokeAsync(HttpContext http, IEspacesDemo espaces, IEspaceCourant courant)
    {
        // Vercel met en cache les réponses de l'API : un visiteur recevrait celles d'un autre.
        http.Response.Headers.CacheControl = "private, no-store";

        if (!limites.AutoriserAdresse(http))
        {
            await RefuserAsync(http, StatusCodes.Status429TooManyRequests, "Trop de demandes. Patientez une minute.");
            return;
        }

        var espace = await espaces.TrouverAsync(http.Request.LireJetonDemo(), http.RequestAborted);
        if (espace is not null)
        {
            if (!limites.AutoriserVisiteur(espace.Id))
            {
                await RefuserAsync(http, StatusCodes.Status429TooManyRequests, "Trop de demandes. Patientez une minute.");
                return;
            }
            courant.Choisir(espace.Id);
        }
        else if (!Ouvertures.Contains(http.Request.Path))
        {
            await RefuserAsync(http, StatusCodes.Status401Unauthorized,
                "Votre espace de démo a expiré. Cliquez sur « Recommencer la démo ».");
            return;
        }
        else if (!limites.AutoriserCreation(http))
        {
            await RefuserAsync(http, StatusCodes.Status429TooManyRequests,
                "Trop de démos ouvertes depuis votre réseau. Réessayez dans une heure.");
            return;
        }

        await suivant(http);
    }

    private static Task RefuserAsync(HttpContext http, int statut, string detail)
    {
        http.Response.StatusCode = statut;
        return http.Response.WriteAsJsonAsync(GestionErreurs.Probleme(statut, detail), options: null,
            "application/problem+json", http.RequestAborted);
    }
}
