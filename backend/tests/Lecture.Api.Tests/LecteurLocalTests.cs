using Lecture.Api.Lecteurs;

namespace Lecture.Api.Tests;

public class LecteurLocalTests
{
    private static Segment S(string texte, double gauche, double y, double taille = 10) =>
        new(1, texte, gauche, gauche + texte.Length * taille / 2, y, taille);

    private static byte[] Facture(int numero)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var chemin = Path.Combine(d.FullName, "donnees-test", "factures", $"facture-{numero:00}.pdf");
            if (File.Exists(chemin))
            {
                return File.ReadAllBytes(chemin);
            }
        }
        throw new FileNotFoundException("Lancez GenerateurFactures.");
    }

    [Fact]
    public async Task Une_vraie_facture_du_modele_A_est_lue_en_entier() =>
        Assert.Equal(
            new FactureLue
            {
                Fournisseur = "Papeterie Lumière", Numero = "PL-2026-0158", Date = new DateOnly(2026, 2, 17),
                NumeroBonCommande = "BC-2026-002", MontantHt = 1120m, MontantTva = 224m, MontantTtc = 1344m
            },
            await new LecteurLocal().LireAsync(new Document(Facture(2), "application/pdf"), default));

    [Fact]
    public async Task Une_erreur_de_calcul_imprimee_est_recopiee_sans_etre_corrigee()
    {
        var lue = await new LecteurLocal().LireAsync(new Document(Facture(16), "application/pdf"), default);
        Assert.Equal((600m, 120m, 730m), (lue.MontantHt, lue.MontantTva, lue.MontantTtc));
    }

    [Fact]
    public async Task Un_scan_une_image_ou_un_PDF_abime_donnent_des_champs_vides()
    {
        var lecteur = new LecteurLocal();
        Assert.Equal(FactureLue.Vide, await lecteur.LireAsync(new Document(Facture(4), "application/pdf"), default));
        Assert.Equal(FactureLue.Vide, await lecteur.LireAsync(new Document([1, 2, 3], "image/png"), default));
        Assert.Equal(FactureLue.Vide,
            await lecteur.LireAsync(new Document([.. "%PDF-1.7 abîmé"u8], "application/pdf"), default));
        Assert.Equal(FactureLue.Vide,
            await lecteur.LireAsync(new Document(Facture(2)[..5000], "application/pdf"), default));
    }

    [Fact]
    public void Deux_valeurs_differentes_laissent_le_champ_vide()
    {
        Assert.Null(LecteurLocal.Lire([S("Total TTC", 300, 100), S("120,00 €", 500, 100),
            S("Total TTC", 300, 50), S("130,00 €", 500, 50)]).MontantTtc);
        Assert.Equal(120m, LecteurLocal.Lire([S("Total TTC", 300, 100), S("120,00 €", 500, 100),
            S("Total TTC", 300, 50), S("120,00 €", 500, 50)]).MontantTtc);
    }

    [Fact]
    public void Le_taux_de_TVA_n_est_pas_pris_pour_le_montant()
    {
        Assert.Equal(5.50m, LecteurLocal.Lire([S("TVA 5,50 %", 300, 100), S("5,50 €", 500, 100)]).MontantTva);
        Assert.Null(LecteurLocal.Lire([S("TVA 5,50 %", 300, 100)]).MontantTva);
    }

    [Fact]
    public void L_echeance_n_est_pas_prise_pour_la_date() =>
        Assert.Null(LecteurLocal.Lire([S("Date d'échéance", 50, 100), S("01/04/2026", 50, 85)]).Date);

    [Theory]
    [InlineData("1 234,56 €", 1234.56)]
    [InlineData("1234.56 EUR", 1234.56)]
    [InlineData("-50,00", -50.0)]
    [InlineData("1,234", null)]
    [InlineData("environ 50,00 €", null)]
    [InlineData("12 34,00", null)]
    public void Un_montant_douteux_reste_vide(string texte, double? attendu) =>
        Assert.Equal((decimal?)attendu, LecteurLocal.Lire([S("Total HT", 300, 100), S(texte, 500, 100)]).MontantHt);

    [Fact]
    public void Une_date_impossible_reste_vide() =>
        Assert.Null(LecteurLocal.Lire([S("Date : 31/02/2026", 50, 100)]).Date);
}
