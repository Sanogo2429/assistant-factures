namespace Lecture.Api.Configuration;

/// <summary>
/// En développement, lit LECTEUR, ANTHROPIC_API_KEY et CLAUDE_MODELE dans le fichier .env du projet.
/// Même principe que dans Factures.Api, mais recopié : les deux services ne partagent aucun code.
/// </summary>
internal static class FichierEnv
{
    private static readonly string[] Utiles = ["LECTEUR", "ANTHROPIC_API_KEY", "CLAUDE_MODELE"];

    public static Dictionary<string, string?> Lire(string dossierDepart)
    {
        for (var dossier = new DirectoryInfo(dossierDepart); dossier is not null; dossier = dossier.Parent)
        {
            var chemin = Path.Combine(dossier.FullName, ".env");
            if (File.Exists(chemin))
            {
                return File.ReadLines(chemin)
                    .Select(ligne => ligne.Split('=', 2))
                    .Where(p => p.Length == 2 && Utiles.Contains(p[0].Trim()))
                    .ToDictionary(p => p[0].Trim(), string? (p) => p[1].Trim());
            }
        }
        return [];
    }
}
