using System.Text;
using Factures.Application;
using Factures.Application.CasUsage;
using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Domain;
using Factures.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Factures.Infrastructure.Tests;

[Collection(CollectionPostgres.Nom)]
public class PersistanceTests(BasePostgres bd)
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly byte[] Pdf = [.. "%PDF-1.7 contenu"u8];

    // Un numéro différent par test : ils partagent la même base.
    private static DonneesFacture Donnees() => new()
    {
        Fournisseur = "Électricité Dupont",
        Numero = $"FA-{Guid.NewGuid():N}",
        Date = new DateOnly(2026, 3, 1),
        MontantHt = 1234.56m,
        MontantTva = 246.91m,
        MontantTtc = 1481.47m
    };

    private static byte[] NouveauPdf() => [.. Pdf, .. Guid.NewGuid().ToByteArray()];

    private Task<FactureDetailDto> DeposerAsync(DonneesFacture donnees, byte[]? contenu = null)
    {
        bd.Lecture.Donnees = donnees;
        return bd.ExecuterAsync<DeposerFacture, FactureDetailDto>(d => d.ExecuterAsync("facture.pdf", contenu ?? NouveauPdf(), Ct));
    }

    private Task<FactureDetailDto> ObtenirAsync(Guid id) =>
        bd.ExecuterAsync<ConsulterFactures, FactureDetailDto>(c => c.ObtenirAsync(id, Ct));

    private Task<FactureDetailDto> CorrigerAsync(FactureDetailDto vue, DonneesFacture donnees) =>
        bd.ExecuterAsync<CorrigerFacture, FactureDetailDto>(
            c => c.ExecuterAsync(vue.Id, vue.Version, DonneesFactureDto.Depuis(donnees), Ct));

    private int NombreDocuments() =>
        Directory.Exists(bd.DossierDocuments) ? Directory.GetFiles(bd.DossierDocuments).Length : 0;

    [Fact]
    public Task Les_migrations_sont_a_jour_avec_le_modele() =>
        bd.ExecuterAsync<FacturesDbContext>(db =>
        {
            Assert.False(db.Database.HasPendingModelChanges());
            return Task.CompletedTask;
        });

    [Fact]
    public async Task Une_facture_relue_est_identique()
    {
        var donnees = Donnees();
        var pdf = NouveauPdf();
        var deposee = await DeposerAsync(donnees, pdf);

        var relue = await ObtenirAsync(deposee.Id);

        Assert.Equal(DonneesFactureDto.Depuis(donnees), relue.Donnees);
        Assert.Equal(deposee.Version, relue.Version);
        Assert.NotEqual(0u, relue.Version);
        Assert.Equal(deposee.Alertes, relue.Alertes);
        Assert.Equal(TypeAlerte.BonAbsent, Assert.Single(relue.Alertes).Type);
        Assert.Equal(StatutFacture.AVerifier, relue.Statut);
        var document = await bd.ExecuterAsync<ConsulterFactures, FichierDto>(c => c.ObtenirDocumentAsync(relue.Id, Ct));
        Assert.Equal(pdf, document.Contenu);
    }

    [Fact]
    public async Task Un_scan_deja_valide_puis_redepose_est_signale_jusqu_au_rejet_de_la_copie()
    {
        var scan = NouveauPdf();
        var premier = await DeposerAsync(new DonneesFacture(), scan);
        premier = await CorrigerAsync(premier, Donnees());
        await bd.ExecuterAsync<ValiderFacture>(v => v.ExecuterAsync(premier.Id, premier.Version, "Sans bon", Ct));

        var copie = await DeposerAsync(new DonneesFacture(), scan);
        Assert.StartsWith("Ce fichier a déjà été déposé le ",
            Assert.Single(copie.Alertes, a => a.Type == TypeAlerte.FichierDejaDepose).Message);

        // La copie rejetée ne compte plus ; l'original validé, si.
        await bd.ExecuterAsync<RejeterFacture>(r => r.ExecuterAsync(copie.Id, copie.Version, "Déjà traitée", Ct));
        var troisieme = await DeposerAsync(new DonneesFacture(), scan);
        Assert.Contains(HeureParis.Afficher(premier.DeposeeLe),
            Assert.Single(troisieme.Alertes, a => a.Type == TypeAlerte.FichierDejaDepose).Message);
    }

    [Fact]
    public async Task Un_scan_illisible_est_enregistre_avec_des_champs_vides_et_des_alertes()
    {
        var deposee = await DeposerAsync(new DonneesFacture());

        var relue = await ObtenirAsync(deposee.Id);

        Assert.Equal(DonneesFactureDto.Depuis(new DonneesFacture()), relue.Donnees);
        Assert.Equal(7, relue.Alertes.Count);
    }

    [Fact]
    public async Task Un_doublon_est_enregistre_et_les_deux_factures_sont_alertees()
    {
        var donnees = Donnees();
        var origine = await DeposerAsync(donnees);
        var copie = await DeposerAsync(donnees with { Fournisseur = "ELECTRICITE DUPONT" });

        Assert.Contains(copie.Alertes, a => a.Type == TypeAlerte.Doublon);
        Assert.Contains((await ObtenirAsync(origine.Id)).Alertes, a => a.Type == TypeAlerte.Doublon);
    }

    [Fact]
    public async Task Rejeter_un_doublon_recalcule_les_alertes_de_l_autre_facture()
    {
        var donnees = Donnees();
        var origine = await DeposerAsync(donnees);
        var copie = await DeposerAsync(donnees);
        Assert.Contains(TypeAlerte.Doublon, await AlertesAsync(origine.Id));

        await bd.ExecuterAsync<RejeterFacture, FactureDetailDto>(
            r => r.ExecuterAsync(copie.Id, copie.Version, "Déposée deux fois", Ct));

        Assert.Equal([TypeAlerte.BonAbsent], await AlertesAsync(origine.Id));
    }

    [Fact]
    public async Task Corriger_un_doublon_recalcule_les_alertes_des_anciennes_et_des_nouvelles_semblables()
    {
        var (donneesA, donneesB) = (Donnees(), Donnees());
        var a = await DeposerAsync(donneesA);
        var b = await DeposerAsync(donneesB);
        var copieDeA = await DeposerAsync(donneesA);

        await CorrigerAsync(copieDeA, donneesB);

        Assert.DoesNotContain(TypeAlerte.Doublon, await AlertesAsync(a.Id));
        Assert.Contains(TypeAlerte.Doublon, await AlertesAsync(b.Id));
        Assert.Contains(TypeAlerte.Doublon, await AlertesAsync(copieDeA.Id));
    }

    [Fact]
    public async Task Importer_un_bon_recalcule_toutes_les_factures_a_verifier_mais_pas_les_autres()
    {
        var numeroBon = $"BC-{Guid.NewGuid():N}";
        var a = await DeposerAsync(Donnees() with { NumeroBonCommande = numeroBon });
        var b = await DeposerAsync(Donnees() with { NumeroBonCommande = numeroBon.ToLowerInvariant() });
        var validee = await DeposerAsync(Donnees() with { NumeroBonCommande = numeroBon });
        await bd.ExecuterAsync<ValiderFacture, FactureDetailDto>(
            v => v.ExecuterAsync(validee.Id, validee.Version, "Bon à venir", Ct));

        await bd.ExecuterAsync<ImporterBonsCommande, ResultatImportDto>(i => i.ExecuterAsync(
            Encoding.UTF8.GetBytes($"numero;fournisseur;montant_ht\n{numeroBon};Electricite Dupont;1234,56"), Ct));

        Assert.Empty(await AlertesAsync(a.Id));
        Assert.Empty(await AlertesAsync(b.Id));
        Assert.Equal([TypeAlerte.BonInconnu], await AlertesAsync(validee.Id));
    }

    private async Task<TypeAlerte[]> AlertesAsync(Guid id) =>
        [.. (await ObtenirAsync(id)).Alertes.Select(a => a.Type)];

    [Fact]
    public async Task Si_l_enregistrement_echoue_le_document_est_supprime_du_disque()
    {
        // La base elle-même refuse cette facture, au moment de l'enregistrement.
        await bd.ExecuterAsync<FacturesDbContext>(db => db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE factures ADD CONSTRAINT panne_simulee CHECK (numero <> 'PANNE')
            """));
        var avant = NombreDocuments();

        await Assert.ThrowsAsync<DbUpdateException>(() => DeposerAsync(Donnees() with { Numero = "PANNE" }));

        Assert.Equal(avant, NombreDocuments());
        await DeposerAsync(Donnees());
        Assert.Equal(avant + 1, NombreDocuments());
    }

    [Fact]
    public async Task Deux_personnes_ont_ouvert_la_meme_facture_la_seconde_recoit_une_erreur()
    {
        var donnees = Donnees();
        var id = (await DeposerAsync(donnees)).Id;
        var vueParAlice = await ObtenirAsync(id);
        var vueParBob = await ObtenirAsync(id);

        var apresAlice = await CorrigerAsync(vueParAlice, donnees with { Fournisseur = "Alice" });
        var erreur = await Assert.ThrowsAsync<ConflitException>(
            () => CorrigerAsync(vueParBob, donnees with { Fournisseur = "Bob" }));

        Assert.Contains("Rechargez la page", erreur.Message);
        Assert.Equal("Alice", (await ObtenirAsync(id)).Donnees.Fournisseur);

        // Après avoir rechargé, la seconde personne peut continuer.
        Assert.NotEqual(vueParAlice.Version, apresAlice.Version);
        await CorrigerAsync(await ObtenirAsync(id), donnees with { Fournisseur = "Bob" });
        Assert.Equal("Bob", (await ObtenirAsync(id)).Donnees.Fournisseur);
    }

    [Fact]
    public async Task Deux_enregistrements_au_meme_instant_le_second_est_refuse()
    {
        var id = (await DeposerAsync(Donnees())).Id;
        await using var alice = bd.NouvelleRequete();
        await using var bob = bd.NouvelleRequete();
        // Les deux ont déjà passé le contrôle de version : seule la base peut encore les départager.
        var parAlice = await alice.ServiceProvider.GetRequiredService<IFactureRepository>().ObtenirAsync(id, Ct);
        var parBob = await bob.ServiceProvider.GetRequiredService<IFactureRepository>().ObtenirAsync(id, Ct);

        parAlice!.Rejeter("Alice", DateTimeOffset.UtcNow);
        parBob!.Rejeter("Bob", DateTimeOffset.UtcNow);
        await alice.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);

        await Assert.ThrowsAsync<ConflitException>(
            () => bob.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct));
        Assert.Equal("Alice", (await ObtenirAsync(id)).Motif);
    }

    [Fact]
    public async Task Refaire_un_controle_identique_ne_change_pas_la_version()
    {
        var facture = await DeposerAsync(Donnees());

        await bd.ExecuterAsync<IServiceProvider>(async services =>
        {
            var suivie = await services.GetRequiredService<IFactureRepository>().ObtenirAsync(facture.Id, Ct);
            suivie!.Controler(new ContexteControle(Bon: null, EstDoublon: false));
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
        });

        Assert.Equal(facture.Version, (await ObtenirAsync(facture.Id)).Version);
    }

    [Fact]
    public async Task Valider_enregistre_la_decision()
    {
        var facture = await DeposerAsync(Donnees());

        await bd.ExecuterAsync<ValiderFacture, FactureDetailDto>(
            v => v.ExecuterAsync(facture.Id, facture.Version, "Achat sans bon", Ct));

        var relue = await ObtenirAsync(facture.Id);
        Assert.Equal(StatutFacture.Validee, relue.Statut);
        Assert.Equal("Achat sans bon", relue.Motif);
        Assert.NotNull(relue.DecideeLe);
    }

    [Fact]
    public async Task La_liste_filtre_par_statut_et_commence_par_la_plus_recente()
    {
        var premiere = await DeposerAsync(Donnees());
        var seconde = await DeposerAsync(Donnees());
        await bd.ExecuterAsync<RejeterFacture, FactureDetailDto>(
            r => r.ExecuterAsync(premiere.Id, premiere.Version, "Erreur", Ct));

        var toutes = (await ListerAsync(null)).Select(f => f.Id).ToList();
        Assert.True(toutes.IndexOf(seconde.Id) < toutes.IndexOf(premiere.Id));
        Assert.DoesNotContain(await ListerAsync(StatutFacture.AVerifier), f => f.Id == premiere.Id);
        Assert.Contains(await ListerAsync(StatutFacture.Rejetee), f => f.Id == premiere.Id);

        Task<IReadOnlyList<FactureResumeDto>> ListerAsync(StatutFacture? statut) =>
            bd.ExecuterAsync<ConsulterFactures, IReadOnlyList<FactureResumeDto>>(c => c.ListerAsync(statut, Ct));
    }

    [Fact]
    public async Task Importer_ajoute_puis_met_a_jour_les_bons_et_les_alertes()
    {
        var numeroBon = $"BC-{Guid.NewGuid():N}";
        var facture = await DeposerAsync(Donnees() with { NumeroBonCommande = numeroBon });
        Assert.Equal(TypeAlerte.BonInconnu, Assert.Single(facture.Alertes).Type);

        Assert.Equal(new ResultatImportDto(1, 0), await ImporterAsync("1234,56"));
        Assert.Empty((await ObtenirAsync(facture.Id)).Alertes);

        Assert.Equal(new ResultatImportDto(0, 1), await ImporterAsync("1000"));
        Assert.Equal(TypeAlerte.EcartMontant, Assert.Single((await ObtenirAsync(facture.Id)).Alertes).Type);

        Task<ResultatImportDto> ImporterAsync(string montant) =>
            bd.ExecuterAsync<ImporterBonsCommande, ResultatImportDto>(i => i.ExecuterAsync(
                Encoding.UTF8.GetBytes($"numero;fournisseur;montant_ht\n{numeroBon};Electricite Dupont;{montant}"), Ct));
    }

    [Fact]
    public async Task Deux_imports_simultanes_du_meme_bon_donnent_une_erreur_claire()
    {
        var numero = $"BC-{Guid.NewGuid():N}";
        await Ajouter();
        await Assert.ThrowsAsync<ConflitException>(Ajouter);

        Task Ajouter() => bd.ExecuterAsync<IServiceProvider>(async services =>
        {
            services.GetRequiredService<IBonCommandeRepository>().Ajouter(new BonCommande(numero, "Dupont", 10m));
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
        });
    }
}
