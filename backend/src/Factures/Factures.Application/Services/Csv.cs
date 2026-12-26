using System.Text;

namespace Factures.Application.Services;

/// <summary>Lecture et écriture de CSV séparés par des points-virgules, comme Excel en français.</summary>
public static class Csv
{
    private const char Separateur = ';';

    /// <summary>Découpe un CSV en lignes de champs, en gérant les guillemets. Les lignes vides sont gardées.</summary>
    public static List<string[]> Lire(string texte)
    {
        var lignes = new List<string[]>();
        var champs = new List<string>();
        var champ = new StringBuilder();
        var entreGuillemets = false;

        for (var i = 0; i < texte.Length; i++)
        {
            var c = texte[i];
            if (entreGuillemets)
            {
                if (c != '"')
                {
                    champ.Append(c);
                }
                else if (i + 1 < texte.Length && texte[i + 1] == '"')
                {
                    champ.Append('"');
                    i++;
                }
                else
                {
                    entreGuillemets = false;
                }
            }
            else if (c == '"' && champ.Length == 0)
            {
                entreGuillemets = true;
            }
            else if (c == Separateur)
            {
                FinirChamp();
            }
            else if (c == '\n')
            {
                FinirLigne();
            }
            else if (c != '\r')
            {
                champ.Append(c);
            }
        }

        if (champ.Length > 0 || champs.Count > 0)
        {
            FinirLigne();
        }
        return lignes;

        void FinirChamp()
        {
            champs.Add(champ.ToString());
            champ.Clear();
        }

        void FinirLigne()
        {
            FinirChamp();
            lignes.Add([.. champs]);
            champs.Clear();
        }
    }

    /// <summary>
    /// Décode un fichier texte. Excel enregistre souvent ses CSV dans l'ancien encodage de Windows :
    /// on l'accepte quand le fichier n'est pas de l'UTF-8 valide.
    /// </summary>
    public static string Decoder(byte[] contenu)
    {
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(contenu).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(contenu);
        }
    }

    public static string EcrireLigne(params string[] champs) =>
        string.Join(Separateur, champs.Select(Proteger)) + "\r\n";

    /// <summary>
    /// Texte venu d'un document externe. Une valeur qui commence par « = », « + », « - » ou « @ »
    /// serait exécutée comme une formule par Excel : l'apostrophe l'en empêche.
    /// </summary>
    public static string TexteExterne(string? texte) =>
        string.IsNullOrEmpty(texte) ? ""
        : texte[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n' ? "'" + texte
        : texte;

    private static string Proteger(string champ) =>
        champ.AsSpan().IndexOfAny(Separateur, '"', '\n') >= 0 || champ.Contains('\r')
            ? $"\"{champ.Replace("\"", "\"\"")}\""
            : champ;
}
