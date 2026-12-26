using System.Text.Encodings.Web;
using System.Text.Json;
using GenerateurFactures;

// Usage, depuis backend/ : dotnet run --project outils/GenerateurFactures -- ../donnees-test
var dossier = Path.GetFullPath(args.FirstOrDefault() ?? "../donnees-test");
if (!File.Exists(Path.Combine(dossier, "bons-commande.csv")))
{
    Console.Error.WriteLine($"{dossier} ne contient pas bons-commande.csv : donnez le chemin de donnees-test.");
    return 1;
}

var factures = JeuDeTest.Creer().ToList();
Directory.CreateDirectory(Path.Combine(dossier, "factures"));
foreach (var facture in factures)
{
    byte[] pdf;
    if (facture.Scan)
    {
        using var scan = new DessinScan();
        Modeles.Dessiner(scan, facture);
        pdf = scan.Terminer();
    }
    else
    {
        var dessin = new DessinPdf();
        Modeles.Dessiner(dessin, facture);
        pdf = dessin.Terminer();
    }
    File.WriteAllBytes(Path.Combine(dossier, "factures", facture.Fichier), pdf);
}

var reponses = factures.Select(f => new
{
    fichier = f.Fichier,
    modele = f.Modele.ToString(),
    scan = f.Scan,
    fournisseur = f.Fournisseur.Nom,
    numero = f.Numero,
    date = f.Date,
    numeroBonCommande = f.Bon,
    montantHt = f.Ht,
    montantTva = f.Tva,
    montantTtc = f.Ttc,
    alertesAttendues = f.AlertesAttendues
});
File.WriteAllText(
    Path.Combine(dossier, "bonnes-reponses.json"),
    JsonSerializer.Serialize(reponses, new JsonSerializerOptions
    {
        WriteIndented = true,
        // Garde les accents lisibles.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    }) + "\n");

Console.WriteLine($"{factures.Count} factures créées dans {dossier}, dont {factures.Count(f => f.Scan)} scans.");
return 0;
