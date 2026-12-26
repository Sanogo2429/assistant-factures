namespace Lecture.Api.Lecteurs;

/// <summary>
/// LecteurLocal d'abord. LecteurClaude ne sert que si l'utilisateur l'a activé, et seulement pour
/// un document sans texte (scan, photo) : les autres ne quittent pas ce serveur.
/// </summary>
/// <param name="claude">Null quand LecteurClaude n'est pas activé.</param>
public sealed class LecteurPrincipal(LecteurLocal local, LecteurClaude? claude) : ILecteurFacture
{
    public Task<FactureLue> LireAsync(Document document, CancellationToken ct)
    {
        if (claude is null)
        {
            return local.LireAsync(document, ct);
        }

        var segments = document.TypeContenu == "application/pdf" ? TextePdf.Extraire(document.Contenu) : [];
        return segments.Count > 0
            ? Task.FromResult(LecteurLocal.Lire(segments))
            : claude.LireAsync(document, ct);
    }
}
