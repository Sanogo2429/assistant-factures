using Factures.Application.Services;

namespace Factures.Application.Tests;

public class FormatFichierTests
{
    [Fact]
    public void Les_trois_formats_acceptes_sont_reconnus()
    {
        Assert.Equal("application/pdf", FormatFichier.Verifier([.. "%PDF-1.4"u8]));
        Assert.Equal("image/png", FormatFichier.Verifier([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]));
        Assert.Equal("image/jpeg", FormatFichier.Verifier([0xFF, 0xD8, 0xFF, 0xE0]));
    }

    [Fact]
    public void Un_autre_contenu_ou_un_fichier_vide_est_refuse()
    {
        Assert.Throws<FichierRefuseException>(() => FormatFichier.Verifier([.. "MZ programme"u8]));
        Assert.Throws<FichierRefuseException>(() => FormatFichier.Verifier([.. "%PD"u8]));
        Assert.Throws<FichierRefuseException>(() => FormatFichier.Verifier([]));
    }

    [Fact]
    public void La_limite_est_de_10_Mo_inclus()
    {
        Assert.Equal("application/pdf", FormatFichier.Verifier(PdfDeTaille(FormatFichier.TailleMax)));
        Assert.Throws<FichierRefuseException>(() => FormatFichier.Verifier(PdfDeTaille(FormatFichier.TailleMax + 1)));
    }

    private static byte[] PdfDeTaille(int taille)
    {
        var contenu = new byte[taille];
        "%PDF-"u8.CopyTo(contenu);
        return contenu;
    }
}
