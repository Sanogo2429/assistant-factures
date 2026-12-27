using Factures.Domain;

namespace Factures.Domain.Tests;

public class FactureTests
{
    private static readonly ContexteControle AvecDoublon = new(Exemples.Bon(), EstDoublon: true);

    [Fact]
    public void Une_nouvelle_facture_est_a_verifier() =>
        Assert.Equal(StatutFacture.AVerifier, Exemples.Facture().Statut);

    [Fact]
    public void L_heure_est_en_UTC_a_la_microseconde_comme_dans_la_base()
    {
        var heureDeParis = new DateTimeOffset(2026, 3, 10, 10, 30, 0, TimeSpan.FromHours(1)).AddTicks(1234567);

        var facture = new Facture(
            Exemples.Donnees, new DocumentOrigine("f.pdf", "application/pdf", "cle"), "abc", heureDeParis);

        Assert.Equal(Exemples.Maintenant.AddTicks(1234560), facture.DeposeeLe);
        Assert.Equal(TimeSpan.Zero, facture.DeposeeLe.Offset);
    }

    [Fact]
    public void Valider_sans_alerte_ne_demande_pas_de_motif()
    {
        var facture = Exemples.Facture();

        facture.Valider(Exemples.SansAnomalie, motif: null, Exemples.Maintenant);

        Assert.Equal(StatutFacture.Validee, facture.Statut);
        Assert.Null(facture.Motif);
        Assert.Equal(Exemples.Maintenant, facture.DecideeLe);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Valider_avec_une_alerte_sans_motif_est_refuse(string? motif)
    {
        var facture = Exemples.Facture();

        Assert.Throws<RegleMetierException>(() => facture.Valider(AvecDoublon, motif, Exemples.Maintenant));

        Assert.Equal(StatutFacture.AVerifier, facture.Statut);
        Assert.Null(facture.DecideeLe);
    }

    [Fact]
    public void Valider_avec_une_alerte_et_un_motif_garde_le_motif_et_les_alertes()
    {
        var facture = Exemples.Facture();

        facture.Valider(AvecDoublon, " Vu avec le fournisseur ", Exemples.Maintenant);

        Assert.Equal(StatutFacture.Validee, facture.Statut);
        Assert.Equal("Vu avec le fournisseur", facture.Motif);
        Assert.Equal(TypeAlerte.Doublon, Assert.Single(facture.Alertes).Type);
    }

    [Fact]
    public void Valider_refait_le_controle_meme_si_le_precedent_etait_bon()
    {
        var facture = Exemples.Facture();
        facture.Controler(Exemples.SansAnomalie);
        Assert.Empty(facture.Alertes);

        Assert.Throws<RegleMetierException>(() => facture.Valider(AvecDoublon, null, Exemples.Maintenant));
    }

    [Theory]
    [MemberData(nameof(Exemples.ChampsObligatoires), MemberType = typeof(Exemples))]
    public void Valider_avec_un_champ_manquant_est_refuse_meme_avec_un_motif(ChampFacture champ)
    {
        var facture = Exemples.Facture(Exemples.DonneesSans(champ));

        Assert.Throws<RegleMetierException>(
            () => facture.Valider(Exemples.SansAnomalie, "Je valide quand même", Exemples.Maintenant));

        Assert.Equal(StatutFacture.AVerifier, facture.Statut);
        Assert.Null(facture.DecideeLe);
    }

    [Theory]
    [MemberData(nameof(Exemples.ChampsObligatoires), MemberType = typeof(Exemples))]
    public void Rejeter_avec_un_champ_manquant_reste_possible(ChampFacture champ)
    {
        var facture = Exemples.Facture(Exemples.DonneesSans(champ));

        facture.Rejeter("Illisible", Exemples.Maintenant);

        Assert.Equal(StatutFacture.Rejetee, facture.Statut);
    }

    [Fact]
    public void Valider_apres_avoir_complete_le_champ_manquant()
    {
        var facture = Exemples.Facture(Exemples.DonneesSans(ChampFacture.Date));

        facture.Corriger(Exemples.Donnees);
        facture.Valider(Exemples.SansAnomalie, null, Exemples.Maintenant);

        Assert.Equal(StatutFacture.Validee, facture.Statut);
    }

    [Fact]
    public void Valider_sans_bon_de_commande_demande_seulement_un_motif()
    {
        var facture = Exemples.Facture(Exemples.DonneesSans(ChampFacture.BonCommande));
        var sansBon = new ContexteControle(Bon: null, EstDoublon: false);

        Assert.Throws<RegleMetierException>(() => facture.Valider(sansBon, null, Exemples.Maintenant));
        facture.Valider(sansBon, "Achat urgent sans bon", Exemples.Maintenant);

        Assert.Equal(StatutFacture.Validee, facture.Statut);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejeter_sans_motif_est_refuse(string? motif)
    {
        var facture = Exemples.Facture();

        Assert.Throws<RegleMetierException>(() => facture.Rejeter(motif, Exemples.Maintenant));

        Assert.Equal(StatutFacture.AVerifier, facture.Statut);
    }

    [Fact]
    public void Rejeter_avec_un_motif()
    {
        var facture = Exemples.Facture();

        facture.Rejeter("Commande annulée", Exemples.Maintenant);

        Assert.Equal(StatutFacture.Rejetee, facture.Statut);
        Assert.Equal("Commande annulée", facture.Motif);
        Assert.Equal(Exemples.Maintenant, facture.DecideeLe);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Une_facture_traitee_ne_change_plus(bool validee)
    {
        var facture = Exemples.Facture();
        if (validee)
        {
            facture.Valider(Exemples.SansAnomalie, null, Exemples.Maintenant);
        }
        else
        {
            facture.Rejeter("Erreur", Exemples.Maintenant);
        }
        var statut = facture.Statut;

        Assert.Throws<FactureDejaTraiteeException>(() => facture.Corriger(Exemples.Donnees));
        Assert.Throws<FactureDejaTraiteeException>(() => facture.Controler(Exemples.SansAnomalie));
        Assert.Throws<FactureDejaTraiteeException>(() => facture.Valider(Exemples.SansAnomalie, "x", Exemples.Maintenant));
        Assert.Throws<FactureDejaTraiteeException>(() => facture.Rejeter("x", Exemples.Maintenant));
        Assert.Equal(statut, facture.Statut);
    }

    [Fact]
    public void Corriger_puis_controler_met_les_alertes_a_jour()
    {
        var facture = Exemples.Facture(Exemples.Donnees with { MontantTtc = 150m });
        facture.Controler(Exemples.SansAnomalie);
        Assert.Single(facture.Alertes);

        facture.Corriger(Exemples.Donnees);
        facture.Controler(Exemples.SansAnomalie);

        Assert.Empty(facture.Alertes);
    }

    [Fact]
    public void Meme_fournisseur_et_meme_numero_font_un_doublon()
    {
        var facture = Exemples.Facture();
        var autre = Exemples.Facture(Exemples.Donnees with { Fournisseur = "DUPONT S.A.R.L.", Numero = "fa-2026-001" });

        Assert.True(facture.EstDoublonDe(autre));
    }

    [Fact]
    public void Une_facture_n_est_pas_son_propre_doublon()
    {
        var facture = Exemples.Facture();
        Assert.False(facture.EstDoublonDe(facture));
    }

    [Fact]
    public void Un_autre_numero_ou_un_autre_fournisseur_n_est_pas_un_doublon()
    {
        var facture = Exemples.Facture();
        Assert.False(facture.EstDoublonDe(Exemples.Facture(Exemples.Donnees with { Numero = "FA-2026-002" })));
        Assert.False(facture.EstDoublonDe(Exemples.Facture(Exemples.Donnees with { Fournisseur = "Durand SA" })));
    }

    [Fact]
    public void Deux_factures_illisibles_ne_sont_pas_des_doublons()
    {
        var sansNumero = Exemples.Donnees with { Numero = null };
        var sansFournisseur = Exemples.Donnees with { Fournisseur = null };

        Assert.False(Exemples.Facture(sansNumero).EstDoublonDe(Exemples.Facture(sansNumero)));
        Assert.False(Exemples.Facture(sansFournisseur).EstDoublonDe(Exemples.Facture(sansFournisseur)));
    }

    [Fact]
    public void Corriger_le_numero_met_a_jour_la_detection_des_doublons()
    {
        var facture = Exemples.Facture(Exemples.Donnees with { Numero = "FA-2026-002" });
        var autre = Exemples.Facture();

        facture.Corriger(Exemples.Donnees);

        Assert.True(facture.EstDoublonDe(autre));
    }

    [Fact]
    public void Rejeter_le_doublon_libere_la_facture_d_origine()
    {
        var origine = Exemples.Facture();
        var copie = Exemples.Facture();
        Assert.True(origine.EstDoublonDe(copie));

        copie.Rejeter("Déposée deux fois", Exemples.Maintenant);

        Assert.False(origine.EstDoublonDe(copie));
    }
}
