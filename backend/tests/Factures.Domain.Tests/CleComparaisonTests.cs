using Factures.Domain;

namespace Factures.Domain.Tests;

public class CleComparaisonTests
{
    [Theory]
    [InlineData("Dupont S.A.R.L.", "DUPONT SARL")]
    [InlineData("Électricité  Générale", "electricite generale")]
    [InlineData("Martin & Fils", "MARTIN FILS")]
    public void Fournisseur_ignore_casse_accents_espaces_et_ponctuation(string a, string b) =>
        Assert.Equal(CleComparaison.Fournisseur(a), CleComparaison.Fournisseur(b));

    [Fact]
    public void Fournisseur_distingue_deux_noms_differents() =>
        Assert.NotEqual(CleComparaison.Fournisseur("Dupont"), CleComparaison.Fournisseur("Durand"));

    [Fact]
    public void Numero_ignore_casse_et_espaces() =>
        Assert.Equal(CleComparaison.Numero("FA-001"), CleComparaison.Numero(" fa - 001 "));

    [Fact]
    public void Numero_garde_la_ponctuation() =>
        Assert.NotEqual(CleComparaison.Numero("1-11"), CleComparaison.Numero("11-1"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_texte_vide_n_a_pas_de_cle(string? texte)
    {
        Assert.Null(CleComparaison.Fournisseur(texte));
        Assert.Null(CleComparaison.Numero(texte));
    }
}
