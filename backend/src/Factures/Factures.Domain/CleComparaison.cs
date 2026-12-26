using System.Globalization;
using System.Text;

namespace Factures.Domain;

/// <summary>
/// Forme simplifiée d'un texte, pour comparer des valeurs écrites différemment.
/// Renvoie null s'il n'y a rien à comparer : deux valeurs vides ne sont jamais « égales ».
/// </summary>
public static class CleComparaison
{
    /// <summary>Ignore casse, accents, espaces et ponctuation : « Dupont S.A.R.L. » = « DUPONT SARL ».</summary>
    public static string? Fournisseur(string? nom) => Simplifier(nom, char.IsLetterOrDigit);

    /// <summary>
    /// Ignore casse, accents et espaces, mais garde la ponctuation :
    /// « 1-11 » et « 11-1 » sont deux numéros différents.
    /// </summary>
    public static string? Numero(string? numero) => Simplifier(numero, c => !char.IsWhiteSpace(c));

    private static string? Simplifier(string? texte, Func<char, bool> garder)
    {
        if (texte is null)
        {
            return null;
        }

        var cle = new StringBuilder(texte.Length);
        foreach (var c in texte.ToUpperInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && garder(c))
            {
                cle.Append(c);
            }
        }

        return cle.Length == 0 ? null : cle.ToString();
    }
}
