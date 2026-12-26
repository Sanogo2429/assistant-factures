using System.Globalization;
using System.Text.Json;

namespace Lecture.Api.Lecteurs;

/// <summary>
/// Vérifie la réponse d'un modèle avant de l'utiliser. Une valeur impossible devient null ;
/// une réponse qui n'a pas la bonne forme est ignorée en entier.
/// </summary>
public static class VerificationReponse
{
    private const int LongueurMax = 200;
    private const decimal MontantMax = 100_000_000m;

    public static FactureLue Verifier(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var r = document.RootElement;
            return r.ValueKind != JsonValueKind.Object
                ? FactureLue.Vide
                : new FactureLue
                {
                    Fournisseur = Texte(r, "fournisseur"),
                    Numero = Reference(r, "numero"),
                    Date = Date(r, "date"),
                    NumeroBonCommande = Reference(r, "numeroBonCommande"),
                    MontantHt = Montant(r, "montantHt"),
                    MontantTva = Montant(r, "montantTva"),
                    MontantTtc = Montant(r, "montantTtc")
                };
        }
        catch (JsonException)
        {
            return FactureLue.Vide;
        }
    }

    private static string? Texte(JsonElement r, string champ)
    {
        if (!r.TryGetProperty(champ, out var valeur) || valeur.ValueKind != JsonValueKind.String)
        {
            return null;
        }
        var texte = valeur.GetString()!.Trim();
        return texte.Length is 0 or > LongueurMax || texte.Any(char.IsControl) ? null : texte;
    }

    /// <summary>Un numéro contient au moins un chiffre et reste court : ce n'est pas une phrase.</summary>
    private static string? Reference(JsonElement r, string champ) =>
        Texte(r, champ) is { Length: <= 50 } texte && texte.Any(char.IsDigit) ? texte : null;

    private static DateOnly? Date(JsonElement r, string champ) =>
        DateOnly.TryParseExact(Texte(r, champ), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
        && date.Year is >= 2000 and < 2100
            ? date
            : null;

    private static decimal? Montant(JsonElement r, string champ) =>
        r.TryGetProperty(champ, out var valeur) && valeur.ValueKind == JsonValueKind.Number
        && valeur.TryGetDecimal(out var montant)
        && decimal.Round(montant, 2) == montant && Math.Abs(montant) <= MontantMax
            ? montant
            : null;
}
