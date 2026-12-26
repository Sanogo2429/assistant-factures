namespace Factures.Application.Services;

/// <summary>
/// Reconnaît un fichier à ses premiers octets. Son nom et le type annoncé par le navigateur
/// ne prouvent rien : un programme peut s'appeler « facture.pdf ».
/// </summary>
public static class FormatFichier
{
    public const int TailleMax = 10 * 1024 * 1024;

    private static readonly byte[] SignaturePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] SignatureJpeg = [0xFF, 0xD8, 0xFF];

    /// <summary>Permet de refuser un fichier trop gros avant de le charger en mémoire.</summary>
    public static void VerifierTaille(long octets)
    {
        if (octets > TailleMax)
        {
            throw new FichierRefuseException("Le fichier dépasse 10 Mo.");
        }
    }

    /// <summary>Renvoie le type réel du fichier, ou refuse le fichier.</summary>
    public static string Verifier(byte[] contenu)
    {
        if (contenu.Length == 0)
        {
            throw new FichierRefuseException("Le fichier est vide.");
        }
        VerifierTaille(contenu.Length);

        ReadOnlySpan<byte> octets = contenu;
        if (octets.StartsWith("%PDF-"u8))
        {
            return "application/pdf";
        }
        if (octets.StartsWith(SignaturePng))
        {
            return "image/png";
        }
        if (octets.StartsWith(SignatureJpeg))
        {
            return "image/jpeg";
        }

        throw new FichierRefuseException("Ce fichier n'est pas un PDF, un PNG ou un JPG.");
    }
}
