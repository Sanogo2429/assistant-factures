namespace Factures.Application;

public sealed class IntrouvableException(string message) : Exception(message);

public sealed class FichierRefuseException(string message) : Exception(message);

public sealed class LectureIndisponibleException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>Import refusé en entier. <see cref="Erreurs"/> contient une phrase par ligne à corriger.</summary>
public sealed class ImportInvalideException(IReadOnlyList<string> erreurs)
    : Exception("Le fichier contient des erreurs : rien n'a été importé.")
{
    public IReadOnlyList<string> Erreurs { get; } = erreurs;
}
