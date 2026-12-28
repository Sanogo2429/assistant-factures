namespace Factures.Application;

public sealed class IntrouvableException(string message) : Exception(message);

/// <summary>Deux personnes ont modifié les mêmes données : la seconde doit recharger avant de recommencer.</summary>
public sealed class ConflitException(Exception? cause = null)
    : Exception("Ces données ont été modifiées par quelqu'un d'autre. Rechargez la page, puis recommencez.", cause);

public sealed class FichierRefuseException(string message) : Exception(message);

public sealed class LectureIndisponibleException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>Import refusé en entier. <see cref="Erreurs"/> contient une phrase par ligne à corriger.</summary>
public sealed class ImportInvalideException(IReadOnlyList<string> erreurs)
    : Exception("Le fichier contient des erreurs : rien n'a été importé.")
{
    public IReadOnlyList<string> Erreurs { get; } = erreurs;
}

/// <summary>Le visiteur de la démo a atteint une limite.</summary>
public sealed class LimiteDemoException(string message) : Exception(message);
