using Factures.Domain;

namespace Factures.Domain.Tests;

public class BonCommandeTests
{
    [Fact]
    public void Un_bon_valide_est_cree_avec_ses_valeurs_nettoyees()
    {
        var bon = new BonCommande(" bc-100 ", " Dupont SARL ", 100m);

        Assert.Equal("bc-100", bon.Numero);
        Assert.Equal("BC-100", bon.CleNumero);
        Assert.Equal("Dupont SARL", bon.Fournisseur);
        Assert.Equal(100m, bon.MontantHt);
    }

    [Theory]
    [InlineData("", "Dupont", 100)]
    [InlineData("BC-1", " ", 100)]
    [InlineData("BC-1", "Dupont", -1)]
    public void Un_bon_incomplet_ou_negatif_est_refuse(string numero, string fournisseur, int montant) =>
        Assert.Throws<RegleMetierException>(() => new BonCommande(numero, fournisseur, montant));

    [Fact]
    public void Une_modification_refusee_ne_change_rien()
    {
        var bon = new BonCommande("BC-1", "Dupont", 100m);

        Assert.Throws<RegleMetierException>(() => bon.Modifier("Durand", -1m));

        Assert.Equal("Dupont", bon.Fournisseur);
        Assert.Equal(100m, bon.MontantHt);
    }
}
