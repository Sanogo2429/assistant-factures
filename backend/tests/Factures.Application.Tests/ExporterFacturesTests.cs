using System.Text;
using Factures.Domain;

namespace Factures.Application.Tests;

public class ExporterFacturesTests
{
    private const string Entete = "Fournisseur;Numéro;Date;Bon de commande;HT;TVA;TTC;Validée le (UTC);Motif";
    private readonly Scenario _s = new();

    private async Task<string[]> LignesAsync()
    {
        var fichier = await _s.Exporter.ExecuterAsync(Scenario.Ct);
        Assert.Equal(Encoding.UTF8.GetPreamble(), fichier.Contenu[..3]);
        return Encoding.UTF8.GetString(fichier.Contenu[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public async Task Seules_les_factures_validees_sont_exportees()
    {
        var validee = await _s.DeposerAsync();
        var rejetee = await _s.DeposerAsync(Scenario.Donnees with { Numero = "FA-002" });
        await _s.DeposerAsync(Scenario.Donnees with { Numero = "FA-003" });
        await _s.Valider.ExecuterAsync(validee, 0, null, Scenario.Ct);
        await _s.Rejeter.ExecuterAsync(rejetee, 0, "Erreur", Scenario.Ct);

        Assert.Equal(
            [Entete, "Dupont SARL;FA-001;01/03/2026;BC-100;100,00;20,00;120,00;10/03/2026 09:30;"],
            await LignesAsync());
    }

    [Fact]
    public async Task Sans_facture_validee_l_export_ne_contient_que_l_entete() =>
        Assert.Equal([Entete], await LignesAsync());

    [Fact]
    public async Task Une_formule_cachee_dans_une_facture_est_neutralisee()
    {
        var id = await _s.DeposerAsync(Scenario.Donnees with { Fournisseur = "=HYPERLINK(\"http://x\";\"y\")" });
        await _s.Valider.ExecuterAsync(id, 0, "+vu; ok", Scenario.Ct);

        var ligne = (await LignesAsync())[1];

        Assert.StartsWith("\"'=HYPERLINK(\"\"http://x\"\";\"\"y\"\")\";FA-001;", ligne);
        Assert.EndsWith(";\"'+vu; ok\"", ligne);
    }

    [Fact]
    public async Task Un_montant_negatif_reste_un_nombre()
    {
        var id = await _s.DeposerAsync(
            Scenario.Donnees with { MontantHt = -100m, MontantTva = -20m, MontantTtc = -120m });
        await _s.Valider.ExecuterAsync(id, 0, "Avoir", Scenario.Ct);

        Assert.Contains(";-100,00;-20,00;-120,00;", (await LignesAsync())[1]);
    }
}
