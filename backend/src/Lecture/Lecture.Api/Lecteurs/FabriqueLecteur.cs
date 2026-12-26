namespace Lecture.Api.Lecteurs;

/// <summary>Assemble le lecteur selon les options. Partagée par l'API et par l'outil de mesure.</summary>
public static class FabriqueLecteur
{
    public static LecteurPrincipal Creer(OptionsLecture options, HttpClient http, ILoggerFactory journaux) =>
        new(new LecteurLocal(), options.ClaudeActif
            ? new LecteurClaude(http, options, journaux.CreateLogger<LecteurClaude>())
            : null);

    public static void Configurer(HttpClient http)
    {
        http.BaseAddress = new Uri("https://api.anthropic.com/");
        // Moins que les 90 s d'attente de Factures.Api, même avec un second essai.
        http.Timeout = TimeSpan.FromSeconds(40);
    }
}
