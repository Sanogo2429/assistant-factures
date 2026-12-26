using System.Globalization;
using System.Text;
using System.Text.Json;
using Lecture.Api.Lecteurs;
using Microsoft.Extensions.Logging;

// Usage, depuis backend/ : dotnet run --project outils/MesureLecture -- ../donnees-test
// Mesure le lecteur choisi par LECTEUR, ANTHROPIC_API_KEY et CLAUDE_MODELE, comme Lecture.Api.
Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var dossier = Path.GetFullPath(args.FirstOrDefault() ?? "../donnees-test");
var fichierReponses = Path.Combine(dossier, "bonnes-reponses.json");
if (!File.Exists(fichierReponses))
{
    Console.Error.WriteLine($"{fichierReponses} est introuvable : lancez d'abord GenerateurFactures.");
    return 1;
}

var attendues = JsonSerializer.Deserialize<List<Attendue>>(
    File.ReadAllText(fichierReponses), JsonSerializerOptions.Web)!;
var options = OptionsLecture.Depuis(Environment.GetEnvironmentVariable);
using var http = new HttpClient();
FabriqueLecteur.Configurer(http);
using var journaux = LoggerFactory.Create(_ => { });
var lecteur = FabriqueLecteur.Creer(options, http, journaux);

var resultats = new List<Resultat>();
foreach (var a in attendues)
{
    var contenu = File.ReadAllBytes(Path.Combine(dossier, "factures", a.Fichier));
    var lue = await lecteur.LireAsync(new Document(contenu, "application/pdf"), default);
    void Noter(string champ, object? attendu, object? lu) => resultats.Add(new(a, champ, attendu, lu));
    Noter("Fournisseur", a.Fournisseur, lue.Fournisseur);
    Noter("Numéro", a.Numero, lue.Numero);
    Noter("Date", a.Date, lue.Date);
    Noter("Bon de commande", a.NumeroBonCommande, lue.NumeroBonCommande);
    Noter("HT", a.MontantHt, lue.MontantHt);
    Noter("TVA", a.MontantTva, lue.MontantTva);
    Noter("TTC", a.MontantTtc, lue.MontantTtc);
}

Console.WriteLine($"{options} - {attendues.Count} factures, {resultats.Count} champs");
Console.WriteLine("Un champ FAUX est plus grave qu'un champ vide : personne n'est alerté.");
Afficher("Modèles A et B (utilisés pour écrire les règles)", r => !r.Facture.Scan && r.Facture.Modele is "A" or "B");
Afficher("Modèle C (mis de côté, jamais utilisé pour les règles)", r => !r.Facture.Scan && r.Facture.Modele == "C");
Afficher("Scans (images sans texte)", r => r.Facture.Scan);

var faux = resultats.Where(r => r.Etat == Etat.Faux).ToList();
Console.WriteLine($"\nChamps FAUX : {faux.Count}");
foreach (var r in faux)
{
    Console.WriteLine($"  {r.Facture.Fichier}  {r.Champ} : lu « {r.Lu} », attendu « {r.Attendu ?? "(rien)"} »");
}
return 0;

void Afficher(string titre, Func<Resultat, bool> filtre)
{
    var groupe = resultats.Where(filtre).ToList();
    if (groupe.Count == 0)
    {
        return;
    }

    Console.WriteLine($"\n{titre} : {groupe.Select(r => r.Facture).Distinct().Count()} factures");
    Console.WriteLine($"  {"",-16} {"justes",12} {"FAUX",12} {"vides",12}");
    foreach (var champ in groupe.GroupBy(r => r.Champ))
    {
        Ligne(champ.Key, [.. champ]);
    }
    Ligne("TOTAL", groupe);
}

static void Ligne(string nom, List<Resultat> r)
{
    string Part(Etat etat)
    {
        var n = r.Count(x => x.Etat == etat);
        return $"{n} ({100.0 * n / r.Count:0} %)";
    }
    Console.WriteLine($"  {nom,-16} {Part(Etat.Juste),12} {Part(Etat.Faux),12} {Part(Etat.Vide),12}");
}

internal sealed record Attendue(
    string Fichier, string Modele, bool Scan, string? Fournisseur, string? Numero, DateOnly? Date,
    string? NumeroBonCommande, decimal? MontantHt, decimal? MontantTva, decimal? MontantTtc);

internal enum Etat { Juste, Faux, Vide }

internal sealed record Resultat(Attendue Facture, string Champ, object? Attendu, object? Lu)
{
    // Rien d'imprimé et rien de lu : c'est juste. Quelque chose de lu là où il n'y a rien : c'est faux.
    public Etat Etat => Equals(Attendu, Lu) ? Etat.Juste : Lu is null ? Etat.Vide : Etat.Faux;
}
