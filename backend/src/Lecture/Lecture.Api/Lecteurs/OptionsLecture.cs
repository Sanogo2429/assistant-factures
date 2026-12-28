namespace Lecture.Api.Lecteurs;

/// <param name="ClaudeChoisi">Vrai si LECTEUR=Claude.</param>
/// <param name="CleApi">Vient de la variable d'environnement ANTHROPIC_API_KEY.</param>
public sealed record OptionsLecture(bool ClaudeChoisi, string? CleApi, string Modele)
{
    public const string ModeleParDefaut = "claude-haiku-5-5";

    /// <summary>Il faut les deux : la clé seule ne suffit jamais à envoyer un document à l'extérieur.</summary>
    public bool ClaudeActif => ClaudeChoisi && CleApi is not null;

    public static OptionsLecture Depuis(Func<string, string?> variable)
    {
        var choisi = Lire("LECTEUR") switch
        {
            null => false,
            var v when v.Equals("Local", StringComparison.OrdinalIgnoreCase) => false,
            var v when v.Equals("Claude", StringComparison.OrdinalIgnoreCase) => true,
            var v => throw new InvalidOperationException($"LECTEUR vaut « {v} » : choisissez Local ou Claude.")
        };
        // La démo est publique : aucun document ne part à l'extérieur, même si une clé traîne dans la configuration.
        if ("true".Equals(Lire("DEMO"), StringComparison.OrdinalIgnoreCase))
        {
            return new(ClaudeChoisi: false, CleApi: null, ModeleParDefaut);
        }
        return new(choisi, Lire("ANTHROPIC_API_KEY"), Lire("CLAUDE_MODELE") ?? ModeleParDefaut);

        string? Lire(string nom) => string.IsNullOrWhiteSpace(variable(nom)) ? null : variable(nom)!.Trim();
    }

    // La clé ne doit jamais apparaître dans un journal.
    public override string ToString() => $"Lecteur {(ClaudeActif ? $"Claude ({Modele})" : "Local")}";
}
