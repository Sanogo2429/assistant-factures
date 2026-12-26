namespace Factures.Api.Configuration;

/// <summary>
/// Lit le fichier .env du projet en développement, pour que F5 dans Visual Studio utilise
/// le même mot de passe que docker-compose. Ailleurs, ce sont de vraies variables d'environnement.
/// </summary>
public static class FichierEnv
{
    /// <summary>Cherche .env dans le dossier, puis dans ses parents. Vide s'il n'existe pas.</summary>
    public static Dictionary<string, string?> Lire(string dossierDepart)
    {
        for (var dossier = new DirectoryInfo(dossierDepart); dossier is not null; dossier = dossier.Parent)
        {
            var chemin = Path.Combine(dossier.FullName, ".env");
            if (File.Exists(chemin))
            {
                return File.ReadLines(chemin)
                    .Select(ligne => ligne.Trim())
                    .Where(ligne => !ligne.StartsWith('#') && ligne.Contains('='))
                    .Select(ligne => ligne.Split('=', 2))
                    .ToDictionary(p => p[0].Trim(), string? (p) => p[1].Trim());
            }
        }
        return [];
    }
}
