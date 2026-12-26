using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

namespace GenerateurFactures;

/// <summary>Page A4 en points (595 × 842), origine en haut à gauche.</summary>
internal interface IDessin
{
    void Texte(double x, double y, double taille, string texte, bool gras = false, bool aDroite = false);
    void Trait(double x1, double y1, double x2, double y2);
}

/// <summary>PDF ordinaire, avec du vrai texte.</summary>
internal sealed class DessinPdf : IDessin
{
    private readonly PdfDocumentBuilder _document = new();
    private readonly PdfPageBuilder _page;
    private readonly PdfDocumentBuilder.AddedFont _normal, _gras;

    public DessinPdf()
    {
        // Les polices intégrées à PdfPig n'ont pas tous les caractères français (« ° » manque).
        _normal = Arial("arial.ttf");
        _gras = Arial("arialbd.ttf");
        _page = _document.AddPage(PageSize.A4);
    }

    private PdfDocumentBuilder.AddedFont Arial(string fichier) => _document.AddTrueTypeFont(
        File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), fichier)));

    public void Texte(double x, double y, double taille, string texte, bool gras, bool aDroite)
    {
        var police = gras ? _gras : _normal;
        if (aDroite)
        {
            x -= _page.MeasureText(texte, taille, new PdfPoint(0, 0), police).Max(l => l.BoundingBox.Right);
        }
        _page.AddText(texte, taille, new PdfPoint(x, 842 - y), police);
    }

    public void Trait(double x1, double y1, double x2, double y2) =>
        _page.DrawLine(new PdfPoint(x1, 842 - y1), new PdfPoint(x2, 842 - y2));

    public byte[] Terminer() => _document.Build();
}

/// <summary>Faux scan : la page est une photo un peu de travers et bruitée, sans aucun texte dans le PDF.</summary>
internal sealed class DessinScan : IDessin, IDisposable
{
    private const float Echelle = 150f / 72f;
    private readonly Bitmap _image = new((int)(595 * Echelle), (int)(842 * Echelle), PixelFormat.Format24bppRgb);
    private readonly Graphics _g;

    public DessinScan()
    {
        _g = Graphics.FromImage(_image);
        _g.Clear(Color.FromArgb(247, 246, 241));
        _g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        _g.SmoothingMode = SmoothingMode.AntiAlias;
        _g.ScaleTransform(Echelle, Echelle);
        _g.TranslateTransform(297, 421);
        _g.RotateTransform(0.8f);
        _g.TranslateTransform(-297, -421);
    }

    public void Texte(double x, double y, double taille, string texte, bool gras, bool aDroite)
    {
        using var police = new Font("Arial", (float)taille, gras ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var format = new StringFormat(StringFormat.GenericTypographic);
        if (aDroite)
        {
            format.Alignment = StringAlignment.Far;
        }
        _g.DrawString(texte, police, Brushes.Black, (float)x, (float)(y - taille), format);
    }

    public void Trait(double x1, double y1, double x2, double y2) =>
        _g.DrawLine(Pens.DimGray, (float)x1, (float)y1, (float)x2, (float)y2);

    public byte[] Terminer()
    {
        _g.ResetTransform();
        var hasard = new Random(2026);
        using (var gris = new SolidBrush(Color.FromArgb(60, 90, 90, 90)))
        {
            for (var i = 0; i < 4000; i++)
            {
                _g.FillRectangle(gris, hasard.Next(_image.Width), hasard.Next(_image.Height), 1, 1);
            }
        }

        using var jpeg = new MemoryStream();
        using var qualite = new EncoderParameters(1);
        qualite.Param[0] = new EncoderParameter(Encoder.Quality, 70L);
        _image.Save(jpeg, ImageCodecInfo.GetImageEncoders().Single(e => e.FormatID == ImageFormat.Jpeg.Guid), qualite);

        var document = new PdfDocumentBuilder();
        document.AddPage(PageSize.A4).AddJpeg(jpeg.ToArray(), new PdfRectangle(0, 0, 595, 842));
        return document.Build();
    }

    public void Dispose()
    {
        _g.Dispose();
        _image.Dispose();
    }
}
