using System.Globalization;
using System.Text.RegularExpressions;

namespace Lecture.Api.Lecteurs;

/// <summary>
/// Lit le texte des PDF avec des règles simples : trouver un libellé connu, puis la valeur à côté ou dessous.
/// Si deux valeurs différentes sont possibles, le champ reste vide : un champ faux est pire qu'un champ vide.
/// Les images et les scans n'ont pas de texte : tout reste vide.
/// </summary>
public sealed partial class LecteurLocal : ILecteurFacture
{
    private const double EcartDessousMax = 25;

    public Task<FactureLue> LireAsync(Document document, CancellationToken ct) =>
        Task.FromResult(document.TypeContenu == "application/pdf"
            ? Lire(TextePdf.Extraire(document.Contenu))
            : FactureLue.Vide);

    public static FactureLue Lire(IReadOnlyList<Segment> segments) => new()
    {
        Fournisseur = LireFournisseur(segments),
        Numero = Chercher(segments, LibelleNumero(), ExtraireReference),
        Date = Chercher(segments, LibelleDate(), ExtraireDate),
        NumeroBonCommande = Chercher(segments, LibelleBon(), ExtraireReference),
        MontantHt = Chercher(segments, LibelleHt(), ExtraireMontant),
        MontantTva = Chercher(segments, LibelleTva(), ExtraireMontant),
        MontantTtc = Chercher(segments, LibelleTtc(), ExtraireMontant)
    };

    // --- Libellés connus. Ils commencent toujours le morceau de texte.

    [GeneratedRegex(@"^(facture n°|numéro de facture)", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleNumero();

    // « Date d'échéance » est une autre date : on n'accepte « date » que seul ou suivi de « d'émission ».
    [GeneratedRegex(@"^date( d['’]émission)?(?=\s*:|\s*$|\s+\d)", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleDate();

    [GeneratedRegex(@"^(bon de commande|réf\. commande)", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleBon();

    [GeneratedRegex(@"^(total|montant) HT\b", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleHt();

    // Le taux fait partie du libellé, pour ne jamais être pris pour le montant.
    [GeneratedRegex(@"^(montant )?TVA\b(\s*\(?\d+([.,]\d+)?\s*%\)?)?", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleTva();

    [GeneratedRegex(@"^(total|net à payer) TTC\b", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleTtc();

    // --- Valeurs. Le morceau entier doit correspondre : on ne pioche pas un nombre dans une phrase.

    [GeneratedRegex(@"^(?=.*\d)[A-Z0-9][A-Z0-9/\-_.]*$", RegexOptions.IgnoreCase)]
    private static partial Regex FormeReference();

    [GeneratedRegex(@"^(-?\d{1,3}(?:[ \u00A0\u202F]?\d{3})*[.,]\d{2}) ?(€|EUR)?$", RegexOptions.IgnoreCase)]
    private static partial Regex FormeMontant();

    [GeneratedRegex(@"^émetteur$", RegexOptions.IgnoreCase)]
    private static partial Regex LibelleEmetteur();

    private static readonly CultureInfo Francais = CreerCultureFrancaise();
    private static readonly string[] FormatsDate = ["d/M/yyyy", "d MMMM yyyy"];

    /// <summary>Définie à la main : la culture fr-FR n'existe pas dans certaines images Docker.</summary>
    private static CultureInfo CreerCultureFrancaise()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        string[] mois =
        [
            "janvier", "février", "mars", "avril", "mai", "juin", "juillet",
            "août", "septembre", "octobre", "novembre", "décembre", ""
        ];
        culture.DateTimeFormat.MonthNames = mois;
        culture.DateTimeFormat.MonthGenitiveNames = mois;
        return culture;
    }

    private static string? ExtraireReference(string texte) => FormeReference().IsMatch(texte) ? texte : null;

    private static DateOnly? ExtraireDate(string texte) =>
        DateOnly.TryParseExact(texte, FormatsDate, Francais, DateTimeStyles.None, out var date) ? date : null;

    private static decimal? ExtraireMontant(string texte)
    {
        var forme = FormeMontant().Match(texte);
        if (!forme.Success)
        {
            return null;
        }
        var chiffres = string.Concat(forme.Groups[1].Value.Where(c => !char.IsWhiteSpace(c))).Replace(',', '.');
        return decimal.Parse(chiffres, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture);
    }

    // --- Recherche

    private static string? Chercher(IReadOnlyList<Segment> s, Regex libelle, Func<string, string?> extraire) =>
        ChercherValeur(s, libelle, extraire) as string;

    private static T? Chercher<T>(IReadOnlyList<Segment> s, Regex libelle, Func<string, T?> extraire) where T : struct =>
        ChercherValeur(s, libelle, texte => extraire(texte)) as T?;

    /// <summary>
    /// Une valeur à côté du libellé prime sur une valeur en dessous : « Total HT » peut aussi être
    /// le titre d'une colonne, avec le prix d'un seul article en dessous.
    /// </summary>
    private static object? ChercherValeur(
        IReadOnlyList<Segment> segments, Regex libelle, Func<string, object?> extraire)
    {
        var aCote = new HashSet<object>();
        var dessous = new HashSet<object>();
        foreach (var segment in segments)
        {
            var trouve = libelle.Match(segment.Texte);
            if (!trouve.Success)
            {
                continue;
            }

            // Dans le même morceau (« Date : 01/02/2026 »), sinon à droite sur la même ligne, sinon en dessous.
            var reste = segment.Texte[trouve.Length..].Trim(' ', ':');
            if (Extraire(reste.Length > 0 ? reste : ADroite(segments, segment)?.Texte) is { } valeur)
            {
                aCote.Add(valeur);
            }
            else if (reste.Length == 0 && Extraire(EnDessous(segments, segment)?.Texte) is { } valeurDessous)
            {
                dessous.Add(valeurDessous);
            }
        }

        // Deux valeurs différentes : on ne choisit pas au hasard.
        var candidats = aCote.Count > 0 ? aCote : dessous;
        return candidats.Count == 1 ? candidats.Single() : null;

        object? Extraire(string? texte) => texte is null ? null : extraire(texte);
    }

    private static Segment? ADroite(IReadOnlyList<Segment> segments, Segment origine) => segments
        .Where(s => s.Page == origine.Page && Math.Abs(s.Y - origine.Y) < 3 && s.Gauche > origine.Droite)
        .MinBy(s => s.Gauche);

    private static Segment? EnDessous(IReadOnlyList<Segment> segments, Segment origine) => segments
        .Where(s => s.Page == origine.Page
                    && s.Y < origine.Y - 3 && origine.Y - s.Y <= EcartDessousMax
                    && s.Gauche < origine.Droite && s.Droite > origine.Gauche)
        .MaxBy(s => s.Y);

    /// <summary>Le nom sous « Émetteur » ou, à défaut, le plus gros texte en haut à gauche de la première page.</summary>
    private static string? LireFournisseur(IReadOnlyList<Segment> segments)
    {
        if (segments.FirstOrDefault(s => LibelleEmetteur().IsMatch(s.Texte)) is { } emetteur)
        {
            return EnDessous(segments, emetteur)?.Texte;
        }

        var premierePage = segments.Where(s => s.Page == 1).ToList();
        if (premierePage.Count == 0)
        {
            return null;
        }

        var haut = premierePage.Max(s => s.Y);
        var enTete = premierePage.Where(s => s.Y > haut - 60).ToList();
        var titre = enTete.MaxBy(s => s.Taille)!;
        var estUnNom = !titre.Texte.StartsWith("facture", StringComparison.OrdinalIgnoreCase)
                       && !titre.Texte.Any(char.IsDigit)
                       && enTete.Count(s => s.Taille >= titre.Taille) == 1;
        return estUnNom ? titre.Texte : null;
    }
}
