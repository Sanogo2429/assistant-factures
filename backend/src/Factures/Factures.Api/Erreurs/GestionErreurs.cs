using Factures.Application;
using Factures.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Erreurs;

/// <summary>
/// Transforme chaque exception en ProblemDetails. Seuls nos propres messages, écrits pour l'utilisateur,
/// sont renvoyés. Le détail d'une erreur inattendue reste dans les journaux du serveur.
/// </summary>
public sealed class GestionErreurs(ILogger<GestionErreurs> journal) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var probleme = exception switch
        {
            // Avant RegleMetierException, dont elle est un cas particulier.
            FactureDejaTraiteeException => Probleme(StatusCodes.Status409Conflict, exception.Message),
            ConflitException => Probleme(StatusCodes.Status409Conflict, exception.Message),
            RegleMetierException or FichierRefuseException or ImportInvalideException =>
                Probleme(StatusCodes.Status400BadRequest, exception.Message),
            IntrouvableException => Probleme(StatusCodes.Status404NotFound, exception.Message),
            LimiteDemoException => Probleme(StatusCodes.Status429TooManyRequests, exception.Message),
            LectureIndisponibleException => Probleme(StatusCodes.Status503ServiceUnavailable, exception.Message),
            _ => Probleme(StatusCodes.Status500InternalServerError,
                "Une erreur inattendue s'est produite. Réessayez plus tard.")
        };
        if (exception is ImportInvalideException import)
        {
            probleme.Extensions["erreurs"] = import.Erreurs;
        }

        // Le journal d'ASP.NET est coupé (appsettings.json) : il traite un simple refus, comme un fichier
        // qui n'est pas un PDF, en erreur du serveur.
        if (probleme.Status == StatusCodes.Status500InternalServerError)
        {
            journal.LogError(exception, "Erreur inattendue.");
        }
        else if (probleme.Status == StatusCodes.Status503ServiceUnavailable)
        {
            journal.LogWarning(exception, "Le service de lecture ne répond pas.");
        }

        http.Response.StatusCode = probleme.Status!.Value;
        await http.Response.WriteAsJsonAsync(probleme, options: null, "application/problem+json", ct);
        return true;
    }

    public static ProblemDetails Probleme(int statut, string detail) =>
        new() { Status = statut, Title = Titre(statut), Detail = detail };

    public static string Titre(int statut) => statut switch
    {
        400 => "Donnée invalide",
        401 => "Espace de démo expiré",
        403 => "Action non permise",
        404 => "Introuvable",
        405 => "Action non permise à cette adresse",
        409 => "Modification impossible",
        413 => "Envoi trop volumineux",
        415 => "Format de données non accepté",
        429 => "Limite atteinte",
        503 => "Lecture indisponible",
        >= 500 => "Erreur du serveur",
        _ => "Demande refusée"
    };
}
