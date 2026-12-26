namespace Lecture.Api.Lecteurs;

/// <summary>Reconnaît un fichier à ses premiers octets, sans se fier au type annoncé.</summary>
public static class TypeDocument
{
    public const int TailleMax = 10 * 1024 * 1024;

    public static string? Detecter(ReadOnlySpan<byte> contenu)
    {
        ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        ReadOnlySpan<byte> jpeg = [0xFF, 0xD8, 0xFF];
        return contenu.StartsWith("%PDF-"u8) ? "application/pdf"
            : contenu.StartsWith(png) ? "image/png"
            : contenu.StartsWith(jpeg) ? "image/jpeg"
            : null;
    }
}
