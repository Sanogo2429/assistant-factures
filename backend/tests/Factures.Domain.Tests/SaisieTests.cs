using Factures.Domain;

namespace Factures.Domain.Tests;

public class SaisieTests
{
    [Fact]
    public void Les_caracteres_invisibles_sont_retires() =>
        Assert.Equal("Dupont SARL", Saisie.Texte("\0Dupont\nSARL\t"));

    [Fact]
    public void Un_texte_trop_long_est_refuse()
    {
        Assert.Equal(200, Saisie.Texte(new string('a', 200))!.Length);
        Assert.Throws<RegleMetierException>(() => Saisie.Texte(new string('a', 201)));
    }

    [Fact]
    public void Un_montant_de_plus_de_deux_decimales_est_refuse_au_lieu_d_etre_arrondi()
    {
        Assert.Equal(10.25m, Saisie.Montant(10.250m));
        Assert.Throws<RegleMetierException>(() => Saisie.Montant(10.255m));
        Assert.Throws<RegleMetierException>(() => new DonneesFacture { MontantHt = 10.255m });
        Assert.Throws<RegleMetierException>(() => new BonCommande("BC-1", "Dupont", 10.255m));
    }

    [Fact]
    public void Un_montant_trop_grand_pour_la_base_est_refuse() =>
        Assert.Throws<RegleMetierException>(() => Saisie.Montant(10_000_000_000_000_000m));
}
