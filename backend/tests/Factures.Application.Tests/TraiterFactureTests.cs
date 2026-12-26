using Factures.Application.Dtos;
using Factures.Domain;

namespace Factures.Application.Tests;

public class TraiterFactureTests
{
    private readonly Scenario _s = new();

    [Fact]
    public async Task Corriger_enregistre_les_donnees_et_refait_les_controles()
    {
        var id = await _s.DeposerAsync(Scenario.Donnees with { MontantTtc = null });
        Assert.Equal([TypeAlerte.ChampManquant], await _s.AlertesAsync(id));

        var detail = await _s.Corriger.ExecuterAsync(id, 0, DonneesFactureDto.Depuis(Scenario.Donnees), Scenario.Ct);

        Assert.Empty(detail.Alertes);
        Assert.Equal(DonneesFactureDto.Depuis(Scenario.Donnees), detail.Donnees);
        Assert.Equal(2, _s.Base.Enregistrements);
    }

    [Fact]
    public async Task Corriger_le_numero_d_une_copie_retire_l_alerte_des_deux_factures()
    {
        var origine = await _s.DeposerAsync();
        var copie = await _s.DeposerAsync();

        await _s.Corriger.ExecuterAsync(
            copie, 0, DonneesFactureDto.Depuis(Scenario.Donnees with { Numero = "FA-002" }), Scenario.Ct);

        Assert.Empty(await _s.AlertesAsync(origine));
        Assert.Empty(await _s.AlertesAsync(copie));
    }

    [Fact]
    public async Task Corriger_un_numero_peut_creer_un_doublon()
    {
        var origine = await _s.DeposerAsync();
        var autre = await _s.DeposerAsync(Scenario.Donnees with { Numero = "FA-002" });

        await _s.Corriger.ExecuterAsync(autre, 0, DonneesFactureDto.Depuis(Scenario.Donnees), Scenario.Ct);

        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(origine));
        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(autre));
    }

    [Fact]
    public async Task Avec_trois_copies_en_corriger_une_laisse_l_alerte_sur_les_deux_autres()
    {
        var a = await _s.DeposerAsync();
        var b = await _s.DeposerAsync();
        var c = await _s.DeposerAsync();

        await _s.Corriger.ExecuterAsync(
            c, 0, DonneesFactureDto.Depuis(Scenario.Donnees with { Numero = "FA-002" }), Scenario.Ct);

        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(a));
        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(b));
        Assert.Empty(await _s.AlertesAsync(c));
    }

    [Fact]
    public async Task Rejeter_la_copie_retire_l_alerte_de_l_original()
    {
        var origine = await _s.DeposerAsync();
        var copie = await _s.DeposerAsync();

        await _s.Rejeter.ExecuterAsync(copie, 0, "Déposée deux fois", Scenario.Ct);

        Assert.Empty(await _s.AlertesAsync(origine));
        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(copie));
    }

    [Fact]
    public async Task Valider_tient_compte_d_un_bon_modifie_depuis_le_depot()
    {
        var id = await _s.DeposerAsync();
        _s.Base.Bons.Single().Modifier("Dupont SARL", 80m);

        await Assert.ThrowsAsync<RegleMetierException>(() => _s.Valider.ExecuterAsync(id, 0, null, Scenario.Ct));
        var detail = await _s.Valider.ExecuterAsync(id, 0, "Prix renégocié", Scenario.Ct);

        Assert.Equal(StatutFacture.Validee, detail.Statut);
        Assert.Equal(TypeAlerte.EcartMontant, Assert.Single(detail.Alertes).Type);
    }

    [Fact]
    public async Task Une_validation_refusee_n_enregistre_rien()
    {
        var id = await _s.DeposerAsync(Scenario.Donnees with { Date = null });

        await Assert.ThrowsAsync<RegleMetierException>(() => _s.Valider.ExecuterAsync(id, 0, "Motif", Scenario.Ct));

        Assert.Equal(1, _s.Base.Enregistrements);
    }

    [Fact]
    public async Task Agir_sur_une_version_depassee_est_refuse()
    {
        var id = await _s.DeposerAsync();
        const uint depassee = 99;

        await Assert.ThrowsAsync<ConflitException>(() => _s.Corriger.ExecuterAsync(
            id, depassee, DonneesFactureDto.Depuis(Scenario.Donnees), Scenario.Ct));
        await Assert.ThrowsAsync<ConflitException>(() => _s.Valider.ExecuterAsync(id, depassee, null, Scenario.Ct));
        await Assert.ThrowsAsync<ConflitException>(() => _s.Rejeter.ExecuterAsync(id, depassee, "x", Scenario.Ct));

        Assert.Equal(1, _s.Base.Enregistrements);
    }

    [Fact]
    public async Task Une_facture_inconnue_est_signalee()
    {
        var id = Guid.NewGuid();
        await Assert.ThrowsAsync<IntrouvableException>(() => _s.Consulter.ObtenirAsync(id, Scenario.Ct));
        await Assert.ThrowsAsync<IntrouvableException>(() => _s.Consulter.ObtenirDocumentAsync(id, Scenario.Ct));
        await Assert.ThrowsAsync<IntrouvableException>(() => _s.Valider.ExecuterAsync(id, 0, null, Scenario.Ct));
        await Assert.ThrowsAsync<IntrouvableException>(() => _s.Rejeter.ExecuterAsync(id, 0, "x", Scenario.Ct));
    }
}
