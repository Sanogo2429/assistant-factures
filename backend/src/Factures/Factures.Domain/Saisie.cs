namespace Factures.Domain;

/// <summary>Ce qui peut être enregistré tel quel. Au-delà, on refuse plutôt que d'arrondir ou de couper.</summary>
public static class Saisie
{
    public const int LongueurMax = 200;
    private const decimal MontantMax = 9_999_999_999_999_999.99m;

    /// <summary>Retire les espaces autour et les caractères invisibles. Renvoie null s'il ne reste rien.</summary>
    public static string? Texte(string? texte)
    {
        if (texte is null)
        {
            return null;
        }

        var propre = string.Concat(texte.Select(c => char.IsControl(c) ? ' ' : c)).Trim();
        if (propre.Length > LongueurMax)
        {
            throw new RegleMetierException($"Un texte ne peut pas dépasser {LongueurMax} caractères.");
        }
        return propre.Length == 0 ? null : propre;
    }

    public static decimal? Montant(decimal? montant)
    {
        if (montant is { } m && (decimal.Round(m, 2) != m || Math.Abs(m) > MontantMax))
        {
            throw new RegleMetierException("Un montant ne peut pas avoir plus de deux décimales, ni dépasser 16 chiffres.");
        }
        return montant;
    }
}
