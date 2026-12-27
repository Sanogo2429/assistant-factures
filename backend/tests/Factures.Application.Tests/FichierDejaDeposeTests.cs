using Factures.Domain;

namespace Factures.Application.Tests;

/// <summary>Un scan n'est pas lu : seule l'empreinte du fichier peut signaler qu'il est redéposé.</summary>
public class FichierDejaDeposeTests
{
    private static readonly DonneesFacture Illisible = new();
    private readonly Scenario _s = new();

    private async Task<string?> MessageAsync(Guid id) =>
        (await _s.Consulter.ObtenirAsync(id, Scenario.Ct)).Alertes
            .SingleOrDefault(a => a.Type == TypeAlerte.FichierDejaDepose)?.Message;

    [Fact]
    public async Task Les_deux_depots_sont_signales_avec_la_date_de_l_autre()
    {
        var premier = await _s.DeposerAsync(Illisible, Scenario.Pdf);
        Assert.Null(await MessageAsync(premier));
        _s.Horloge.Maintenant = _s.Horloge.Maintenant.AddDays(1);

        var second = await _s.DeposerAsync(Illisible, Scenario.Pdf);

        Assert.Equal("Ce fichier a déjà été déposé le 10/03/2026 10:30.", await MessageAsync(second));
        Assert.Equal("Ce fichier a de nouveau été déposé le 11/03/2026 10:30.", await MessageAsync(premier));
    }

    [Fact]
    public async Task Un_autre_fichier_n_est_pas_signale()
    {
        await _s.DeposerAsync(Illisible);
        Assert.Null(await MessageAsync(await _s.DeposerAsync(Illisible)));
    }

    [Fact]
    public async Task Rejeter_un_depot_retire_l_alerte_de_l_autre()
    {
        var premier = await _s.DeposerAsync(Illisible, Scenario.Pdf);
        var second = await _s.DeposerAsync(Illisible, Scenario.Pdf);

        await _s.Rejeter.ExecuterAsync(premier, 0, "Erreur", Scenario.Ct);

        Assert.Null(await MessageAsync(second));
        Assert.Null(await MessageAsync(await _s.DeposerAsync(Illisible)));
    }

    [Fact]
    public async Task Redeposer_un_scan_valide_demande_un_motif_meme_une_fois_corrige_autrement()
    {
        var premier = await _s.DeposerAsync(contenu: Scenario.Pdf);
        await _s.Valider.ExecuterAsync(premier, 0, null, Scenario.Ct);
        var copie = await _s.DeposerAsync(Illisible, Scenario.Pdf);
        var corrigee = Dtos.DonneesFactureDto.Depuis(Scenario.Donnees with { Numero = "AUTRE" });
        await _s.Corriger.ExecuterAsync(copie, 0, corrigee, Scenario.Ct);

        await Assert.ThrowsAsync<RegleMetierException>(() => _s.Valider.ExecuterAsync(copie, 0, null, Scenario.Ct));
        await _s.Valider.ExecuterAsync(copie, 0, "Deux factures dans un même scan", Scenario.Ct);
    }

    [Fact]
    public async Task Un_doublon_sans_lien_avec_le_fichier_redepose_garde_son_alerte()
    {
        // B et C sont doublons ; A vient du même fichier que B. Rejeter A ne doit rien changer entre B et C.
        var a = await _s.DeposerAsync(Scenario.Donnees with { Numero = "A" }, Scenario.Pdf);
        var b = await _s.DeposerAsync(contenu: Scenario.Pdf);
        await _s.DeposerAsync();

        await _s.Rejeter.ExecuterAsync(a, 0, "Erreur", Scenario.Ct);

        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(b));
    }
}
