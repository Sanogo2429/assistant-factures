using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Lecture.Api.Lecteurs;

/// <summary>Morceau de texte continu, avec sa place dans la page (en points, Y vers le haut).</summary>
public sealed record Segment(int Page, string Texte, double Gauche, double Droite, double Y, double Taille);

/// <summary>Extrait d'un PDF son texte et la position de chaque morceau.</summary>
public static class TextePdf
{
    private const int PagesMax = 20;

    /// <summary>Vide si le PDF n'a pas de texte (scan) ou ne peut pas être ouvert (abîmé, protégé).</summary>
    public static IReadOnlyList<Segment> Extraire(byte[] pdf)
    {
        try
        {
            using var document = PdfDocument.Open(pdf);
            var segments = new List<Segment>();
            for (var page = 1; page <= Math.Min(document.NumberOfPages, PagesMax); page++)
            {
                segments.AddRange(Decouper(page, document.GetPage(page).GetWords()));
            }
            return segments;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // PdfPig lève des exceptions très variées sur un PDF abîmé : toutes veulent dire « illisible ».
            return [];
        }
    }

    /// <summary>
    /// Regroupe les mots d'une même ligne. Un grand vide sépare deux morceaux :
    /// deux colonnes côte à côte ne doivent pas être mélangées.
    /// </summary>
    private static IEnumerable<Segment> Decouper(int page, IEnumerable<Word> mots)
    {
        var lignes = new List<List<Word>>();
        foreach (var mot in mots.Where(m => !string.IsNullOrWhiteSpace(m.Text)).OrderByDescending(Base))
        {
            if (lignes.Count > 0 && Math.Abs(Base(lignes[^1][0]) - Base(mot)) < 2)
            {
                lignes[^1].Add(mot);
            }
            else
            {
                lignes.Add([mot]);
            }
        }

        foreach (var ligne in lignes)
        {
            var morceau = new List<Word>();
            foreach (var mot in ligne.OrderBy(m => m.BoundingBox.Left))
            {
                if (morceau.Count > 0 && mot.BoundingBox.Left - morceau[^1].BoundingBox.Right > Corps(mot))
                {
                    yield return Assembler(page, morceau);
                    morceau = [];
                }
                morceau.Add(mot);
            }
            yield return Assembler(page, morceau);
        }
    }

    private static Segment Assembler(int page, List<Word> mots) =>
        new(page, string.Join(' ', mots.Select(m => m.Text)),
            mots[0].BoundingBox.Left, mots[^1].BoundingBox.Right, Base(mots[0]), mots.Max(Corps));

    private static double Base(Word mot) => mot.Letters[0].StartBaseLine.Y;
    private static double Corps(Word mot) => mot.Letters[0].PointSize;
}
