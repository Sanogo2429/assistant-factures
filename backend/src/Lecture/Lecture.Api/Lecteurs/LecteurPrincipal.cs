namespace Lecture.Api.Lecteurs;

/// <summary>
/// LecteurLocal d'abord. Si LecteurClaude est activé, il reçoit seulement les documents où LecteurLocal
/// a laissé un champ obligatoire vide : scans, photos et mises en page inconnues.
/// </summary>
/// <param name="claude">Null quand LecteurClaude n'est pas activé : rien ne quitte alors ce serveur.</param>
public sealed class LecteurPrincipal(LecteurLocal local, LecteurClaude? claude) : ILecteurFacture
{
    public async Task<FactureLue> LireAsync(Document document, CancellationToken ct)
    {
        var parLocal = await local.LireAsync(document, ct);
        return claude is null || EstComplete(parLocal)
            ? parLocal
            : Fusionner(parLocal, await claude.LireAsync(document, ct));
    }

    /// <summary>Le bon de commande ne compte pas : une facture peut légitimement ne pas en avoir.</summary>
    private static bool EstComplete(FactureLue f) => f is
    {
        Fournisseur: not null, Numero: not null, Date: not null,
        MontantHt: not null, MontantTva: not null, MontantTtc: not null
    };

    /// <summary>
    /// Garde les valeurs de LecteurLocal et complète avec celles de LecteurClaude.
    /// S'ils se contredisent, l'un des deux a tort sans qu'on sache lequel : le champ reste vide.
    /// </summary>
    public static FactureLue Fusionner(FactureLue local, FactureLue claude) => new()
    {
        Fournisseur = Choisir(local.Fournisseur, claude.Fournisseur, char.IsLetterOrDigit),
        Numero = Choisir(local.Numero, claude.Numero, c => !char.IsWhiteSpace(c)),
        Date = Choisir(local.Date, claude.Date),
        NumeroBonCommande = Choisir(local.NumeroBonCommande, claude.NumeroBonCommande, c => !char.IsWhiteSpace(c)),
        MontantHt = Choisir(local.MontantHt, claude.MontantHt),
        MontantTva = Choisir(local.MontantTva, claude.MontantTva),
        MontantTtc = Choisir(local.MontantTtc, claude.MontantTtc)
    };

    private static T? Choisir<T>(T? local, T? claude) where T : struct =>
        local is null ? claude
        : claude is null || local.Equals(claude) ? local
        : null;

    /// <summary>« DUPONT SARL » et « Dupont SARL » ne se contredisent pas : on compare sans la casse.</summary>
    private static string? Choisir(string? local, string? claude, Func<char, bool> compte)
    {
        return local is null ? claude
            : claude is null || Cle(local).Equals(Cle(claude), StringComparison.OrdinalIgnoreCase) ? local
            : null;

        string Cle(string texte) => string.Concat(texte.Where(compte));
    }
}
