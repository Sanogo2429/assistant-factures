using System.Text;
using Factures.Application.Dtos;
using Factures.Domain;

namespace Factures.Application.Tests;

public class ImporterBonsCommandeTests
{
    private readonly Scenario _s = new(avecBon: false);

    private Task<ResultatImportDto> ImporterAsync(string csv) =>
        _s.Importer.ExecuterAsync(Encoding.UTF8.GetBytes(csv), Scenario.Ct);

    private async Task<IReadOnlyList<string>> ErreursAsync(string csv)
    {
        var e = await Assert.ThrowsAsync<ImportInvalideException>(() => ImporterAsync(csv));
        Assert.Empty(_s.Base.Bons);
        Assert.Equal(0, _s.Base.Enregistrements);
        return e.Erreurs;
    }

    [Theory]
    [InlineData("1234,56")]
    [InlineData("1234.56")]
    [InlineData("1 234,56")]
    [InlineData("1\u202f234,56")]
    [InlineData("\"1234,56\"")]
    public async Task Les_ecritures_courantes_d_un_montant_sont_acceptees(string montant)
    {
        await ImporterAsync($"numero;fournisseur;montant_ht\nBC-1;Dupont;{montant}\n");
        Assert.Equal(1234.56m, Assert.Single(_s.Base.Bons).MontantHt);
    }

    [Fact]
    public async Task L_ordre_des_colonnes_les_lignes_vides_et_les_guillemets_sont_geres()
    {
        await ImporterAsync("\uFEFFMontant HT;Numéro;Fournisseur\r\n\r\n100;BC-1;\"Dupont; \"\"Fils\"\"\"\r\n;;\r\n");

        var bon = Assert.Single(_s.Base.Bons);
        Assert.Equal("Dupont; \"Fils\"", bon.Fournisseur);
        Assert.Equal("BC-1", bon.Numero);
    }

    [Fact]
    public async Task Un_fichier_en_ancien_encodage_Windows_garde_ses_accents()
    {
        await _s.Importer.ExecuterAsync(
            Encoding.Latin1.GetBytes("numéro;fournisseur;montant_ht\nBC-1;Électricité;100"), Scenario.Ct);
        Assert.Equal("Électricité", Assert.Single(_s.Base.Bons).Fournisseur);
    }

    [Fact]
    public async Task Une_seule_erreur_bloque_tout_et_chaque_erreur_indique_sa_ligne()
    {
        var erreurs = await ErreursAsync("""
            numero;fournisseur;montant_ht
            BC-1;Dupont;100
            BC-2;Dupont;abc
            BC-3;Dupont;1,234
            bc-1;Dupont;50
            ;Dupont;50
            BC-6;Dupont
            BC-7;Dupont;-5
            """);

        Assert.Equal(
            ["Ligne 3", "Ligne 4", "Ligne 5", "Ligne 6", "Ligne 7", "Ligne 8"],
            erreurs.Select(e => e[..7]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("numero;fournisseur\nBC-1;Dupont")]
    [InlineData("numero;fournisseur;montant_ht\n")]
    public async Task Un_fichier_vide_ou_sans_les_bonnes_colonnes_est_refuse(string csv) =>
        Assert.Single(await ErreursAsync(csv));

    [Fact]
    public async Task Un_bon_deja_connu_est_mis_a_jour()
    {
        await ImporterAsync("numero;fournisseur;montant_ht\nBC-1;Dupont;100");

        var resultat = await ImporterAsync("numero;fournisseur;montant_ht\nbc-1;Durand;200\nBC-2;Dupont;50");

        Assert.Equal(new ResultatImportDto(Ajoutes: 1, MisAJour: 1), resultat);
        Assert.Equal(2, _s.Base.Bons.Count);
        Assert.Equal(200m, _s.Base.Bons[0].MontantHt);
        Assert.Equal("Durand", _s.Base.Bons[0].Fournisseur);
    }

    [Fact]
    public async Task L_arrivee_du_bon_retire_l_alerte_bon_inconnu_mais_pas_le_doublon()
    {
        var a = await _s.DeposerAsync();
        var b = await _s.DeposerAsync();
        Assert.Equal([TypeAlerte.Doublon, TypeAlerte.BonInconnu], await _s.AlertesAsync(a));

        await ImporterAsync("numero;fournisseur;montant_ht\nBC-100;Dupont SARL;100");

        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(a));
        Assert.Equal([TypeAlerte.Doublon], await _s.AlertesAsync(b));
    }

    [Fact]
    public async Task Une_facture_deja_validee_n_est_pas_touchee_par_un_import()
    {
        var id = await _s.DeposerAsync();
        await _s.Valider.ExecuterAsync(id, 0, "Bon à venir", Scenario.Ct);

        await ImporterAsync("numero;fournisseur;montant_ht\nBC-100;Dupont SARL;100");

        Assert.Equal([TypeAlerte.BonInconnu], await _s.AlertesAsync(id));
    }
}
