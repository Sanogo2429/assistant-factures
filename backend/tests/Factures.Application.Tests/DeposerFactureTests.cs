using Factures.Domain;

namespace Factures.Application.Tests;

public class DeposerFactureTests
{
    private readonly Scenario _s = new();

    [Fact]
    public async Task Une_facture_correcte_est_enregistree_sans_alerte_avec_son_document()
    {
        var detail = await _s.Deposer.ExecuterAsync("facture.pdf", Scenario.Pdf, Scenario.Ct);

        Assert.Equal(StatutFacture.AVerifier, detail.Statut);
        Assert.Empty(detail.Alertes);
        Assert.Equal(1, _s.Base.Enregistrements);
        var document = await _s.Consulter.ObtenirDocumentAsync(detail.Id, Scenario.Ct);
        Assert.Equal(Scenario.Pdf, document.Contenu);
        Assert.Equal("application/pdf", document.TypeContenu);
    }

    [Fact]
    public async Task Un_fichier_refuse_n_est_ni_lu_ni_stocke()
    {
        await Assert.ThrowsAsync<FichierRefuseException>(
            () => _s.Deposer.ExecuterAsync("facture.pdf", [.. "MZ virus"u8], Scenario.Ct));

        Assert.Equal(0, _s.Lecture.Appels);
        Assert.Empty(_s.Stockage.Fichiers);
    }

    [Fact]
    public async Task Si_la_lecture_est_en_panne_rien_n_est_enregistre()
    {
        _s.Lecture.EnPanne = true;

        await Assert.ThrowsAsync<LectureIndisponibleException>(() => _s.DeposerAsync());

        Assert.Empty(_s.Base.Factures);
        Assert.Empty(_s.Stockage.Fichiers);
    }

    [Fact]
    public async Task Un_scan_illisible_est_enregistre_avec_des_champs_vides_et_des_alertes()
    {
        var id = await _s.DeposerAsync(new DonneesFacture());

        var facture = Assert.Single(_s.Base.Factures);
        Assert.Equal(id, facture.Id);
        Assert.Equal(new DonneesFacture(), facture.Donnees);
        Assert.Single(_s.Stockage.Fichiers);
        Assert.Equal(6, facture.Alertes.Count(a => a.Type == TypeAlerte.ChampManquant));
        Assert.Equal(TypeAlerte.BonAbsent, facture.Alertes[^1].Type);
    }

    [Fact]
    public async Task Si_la_base_est_en_panne_le_fichier_est_supprime()
    {
        _s.Base.EnPanne = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _s.DeposerAsync());

        Assert.Empty(_s.Stockage.Fichiers);
    }

    [Theory]
    [InlineData(@"C:\Users\moi\facture.pdf", "facture.pdf")]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("dossier/", "facture")]
    public async Task Le_nom_du_fichier_est_debarrasse_de_son_chemin(string nom, string attendu) =>
        Assert.Equal(attendu, (await _s.Deposer.ExecuterAsync(nom, Scenario.Pdf, Scenario.Ct)).NomFichier);

    [Fact]
    public async Task Deposer_un_doublon_alerte_les_deux_factures()
    {
        var origine = await _s.DeposerAsync();
        var copie = await _s.DeposerAsync();

        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(origine));
        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(copie));
    }

    [Fact]
    public async Task Une_facture_deja_validee_garde_ses_alertes_mais_signale_le_doublon_sur_la_copie()
    {
        var origine = await _s.DeposerAsync();
        await _s.Valider.ExecuterAsync(origine, 0, null, Scenario.Ct);

        var copie = await _s.DeposerAsync();

        Assert.Empty(await _s.AlertesAsync(origine));
        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(copie));
    }
}
