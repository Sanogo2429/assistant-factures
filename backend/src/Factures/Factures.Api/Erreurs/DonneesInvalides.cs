using Factures.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Erreurs;

/// <summary>
/// Réponse quand la requête elle-même est mal formée. Les messages d'origine sont en anglais et citent
/// des types C# : on n'en garde que le nom des champs.
/// </summary>
public static class DonneesInvalides
{
    public static IActionResult Repondre(ActionContext contexte)
    {
        var tropGros = contexte.HttpContext.Request.ContentLength > FormatFichier.TailleMax;
        var champs = contexte.ModelState
            .Where(entree => entree.Value?.Errors.Count > 0)
            .Select(entree => entree.Key.StartsWith("$.") ? entree.Key[2..] : entree.Key)
            .Where(champ => champ.Length > 0 && champ[0] != '$')
            .ToArray();

        var probleme = GestionErreurs.Probleme(StatusCodes.Status400BadRequest,
            tropGros ? "Le fichier dépasse 10 Mo." : "Certaines données envoyées sont absentes ou invalides.");
        if (champs.Length > 0)
        {
            probleme.Extensions["champs"] = champs;
        }
        return new BadRequestObjectResult(probleme) { ContentTypes = { "application/problem+json" } };
    }
}
