using Factures.Api.Erreurs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Factures.Api.Demo;

/// <summary>Activé par la variable d'environnement DEMO=true, désactivé sinon.</summary>
public sealed record ModeDemo(bool Actif);

/// <summary>Refuse l'action en démo, avant même de lire le fichier envoyé.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class InterditEnDemoAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext contexte)
    {
        if (contexte.HttpContext.RequestServices.GetRequiredService<ModeDemo>().Actif)
        {
            contexte.Result = Reponses.Probleme(StatusCodes.Status403Forbidden,
                "La démo n'accepte aucun fichier personnel. Choisissez une facture d'exemple.");
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext contexte)
    {
    }
}

/// <summary>Hors démo, l'adresse n'existe pas.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DemoSeulementAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext contexte)
    {
        if (!contexte.HttpContext.RequestServices.GetRequiredService<ModeDemo>().Actif)
        {
            contexte.Result = Reponses.Probleme(StatusCodes.Status404NotFound, "Cette adresse n'existe pas.");
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext contexte)
    {
    }
}

internal static class Reponses
{
    public static ObjectResult Probleme(int statut, string detail) =>
        new(GestionErreurs.Probleme(statut, detail)) { StatusCode = statut, ContentTypes = { "application/problem+json" } };
}
