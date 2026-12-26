using System.Globalization;
using Factures.Domain;

namespace Factures.Domain.Tests;

public class ControleFactureTests
{
    private static IReadOnlyList<Alerte> Controler(DonneesFacture donnees, BonCommande? bon, bool doublon = false) =>
        ControleFacture.Controler(donnees, new ContexteControle(bon, doublon));

    private static decimal Montant(string texte) => decimal.Parse(texte, CultureInfo.InvariantCulture);

    [Fact]
    public void Une_facture_coherente_n_a_aucune_alerte() =>
        Assert.Empty(Controler(Exemples.Donnees, Exemples.Bon()));

    [Theory]
    [MemberData(nameof(Exemples.ChampsObligatoires), MemberType = typeof(Exemples))]
    public void Un_champ_manquant_donne_une_seule_alerte_sur_ce_champ(ChampFacture champ)
    {
        var alerte = Assert.Single(Controler(Exemples.DonneesSans(champ), Exemples.Bon()));

        Assert.Equal(TypeAlerte.ChampManquant, alerte.Type);
        Assert.Equal(champ, alerte.Champ);
    }

    [Fact]
    public void Un_texte_vide_compte_comme_manquant()
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees with { Numero = "  " }, Exemples.Bon()));
        Assert.Equal(TypeAlerte.ChampManquant, alerte.Type);
    }

    [Fact]
    public void Un_montant_a_zero_n_est_pas_manquant() =>
        Assert.Empty(Controler(Exemples.Donnees with { MontantTva = 0m, MontantTtc = 100m }, Exemples.Bon()));

    [Theory]
    [InlineData("120.02")]
    [InlineData("119.98")]
    public void Un_ecart_de_total_egal_a_la_tolerance_est_accepte(string ttc) =>
        Assert.Empty(Controler(Exemples.Donnees with { MontantTtc = Montant(ttc) }, Exemples.Bon()));

    [Theory]
    [InlineData("120.03")]
    [InlineData("119.97")]
    public void Un_ecart_de_total_au_dela_de_la_tolerance_est_signale(string ttc)
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees with { MontantTtc = Montant(ttc) }, Exemples.Bon()));
        Assert.Equal(TypeAlerte.TotalIncoherent, alerte.Type);
    }

    [Fact]
    public void Un_doublon_est_signale()
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees, Exemples.Bon(), doublon: true));
        Assert.Equal(TypeAlerte.Doublon, alerte.Type);
    }

    [Fact]
    public void Un_bon_absent_est_signale_une_seule_fois()
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees with { NumeroBonCommande = null }, bon: null));
        Assert.Equal(TypeAlerte.BonAbsent, alerte.Type);
    }

    [Fact]
    public void Un_bon_inconnu_est_signale()
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees, bon: null));
        Assert.Equal(TypeAlerte.BonInconnu, alerte.Type);
    }

    [Fact]
    public void Un_mauvais_fournisseur_est_signale()
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees, Exemples.Bon(fournisseur: "Durand SA")));
        Assert.Equal(TypeAlerte.MauvaisFournisseur, alerte.Type);
    }

    [Fact]
    public void Le_meme_fournisseur_ecrit_autrement_est_accepte() =>
        Assert.Empty(Controler(Exemples.Donnees, Exemples.Bon(fournisseur: "DUPONT S.A.R.L.")));

    [Theory]
    [InlineData("100.02")]
    [InlineData("99.98")]
    public void Un_ecart_avec_le_bon_egal_a_la_tolerance_est_accepte(string montantBon) =>
        Assert.Empty(Controler(Exemples.Donnees, Exemples.Bon(montantHt: Montant(montantBon))));

    [Theory]
    [InlineData("100.03")]
    [InlineData("99.97")]
    public void Un_ecart_avec_le_bon_au_dela_de_la_tolerance_est_signale(string montantBon)
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees, Exemples.Bon(montantHt: Montant(montantBon))));
        Assert.Equal(TypeAlerte.EcartMontant, alerte.Type);
    }

    [Fact]
    public void Plusieurs_erreurs_donnent_plusieurs_alertes()
    {
        var donnees = Exemples.Donnees with { Date = null, MontantTtc = 150m };

        var types = Controler(donnees, Exemples.Bon("Durand SA", 80m), doublon: true).Select(a => a.Type);

        Assert.Equal(
            [TypeAlerte.ChampManquant, TypeAlerte.TotalIncoherent, TypeAlerte.Doublon,
             TypeAlerte.MauvaisFournisseur, TypeAlerte.EcartMontant],
            types);
    }

    [Fact]
    public void Le_message_affiche_les_montants_a_la_francaise()
    {
        var alerte = Assert.Single(Controler(Exemples.Donnees with { MontantTtc = 1250.5m }, Exemples.Bon()));
        Assert.Equal("HT + TVA = 120,00 €, mais le TTC indiqué est 1250,50 €.", alerte.Message);
    }

    [Fact]
    public void Comparer_avec_un_autre_bon_que_celui_de_la_facture_est_une_erreur_de_programmation() =>
        Assert.Throws<ArgumentException>(
            () => Controler(Exemples.Donnees with { NumeroBonCommande = "BC-999" }, Exemples.Bon()));
}
