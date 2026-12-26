using Lecture.Api.Lecteurs;
using Microsoft.AspNetCore.Mvc;

namespace Lecture.Api.Controllers;

[ApiController]
[Route("lectures")]
public sealed class LecturesController(ILecteurFacture lecteur) : ControllerBase
{
    /// <summary>
    /// Le fichier est le corps de la requête. Un document illisible donne 200 avec des champs vides.
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(TypeDocument.TailleMax)]
    public async Task<ActionResult<FactureLue>> Lire(CancellationToken ct)
    {
        using var memoire = new MemoryStream();
        await Request.Body.CopyToAsync(memoire, ct);
        var contenu = memoire.ToArray();

        // Vérifié ici aussi : ce service ne suppose pas que son appelant l'a fait.
        if (TypeDocument.Detecter(contenu) is not { } type)
        {
            return Problem("Ce fichier n'est pas un PDF, un PNG ou un JPG.", statusCode: 400, title: "Donnée invalide");
        }

        try
        {
            return await lecteur.LireAsync(new Document(contenu, type), ct);
        }
        catch (LectureImpossibleException e)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<LecturesController>>()
                .LogError(e, "Lecture impossible.");
            return Problem("Le lecteur ne répond pas.", statusCode: 503, title: "Lecture indisponible");
        }
    }
}
