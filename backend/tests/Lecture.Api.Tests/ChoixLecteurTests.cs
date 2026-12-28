using System.Net;
using System.Text.Json.Nodes;
using Lecture.Api.Lecteurs;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lecture.Api.Tests;

public class ChoixLecteurTests
{
    private static OptionsLecture Options(string? lecteur, string? cle, string? modele = null) =>
        OptionsLecture.Depuis(nom => nom switch
        {
            "LECTEUR" => lecteur,
            "ANTHROPIC_API_KEY" => cle,
            "CLAUDE_MODELE" => modele,
            _ => null
        });

    [Theory]
    [InlineData(null, "cle", false)]
    [InlineData("Local", "cle", false)]
    [InlineData("Claude", null, false)]
    [InlineData("Claude", " ", false)]
    [InlineData("claude", "cle", true)]
    public void Claude_demande_la_cle_ET_le_choix(string? lecteur, string? cle, bool actif) =>
        Assert.Equal(actif, Options(lecteur, cle).ClaudeActif);

    [Fact]
    public void En_demo_Claude_est_impossible_meme_avec_une_cle()
    {
        var options = OptionsLecture.Depuis(nom => nom switch { "DEMO" => "true", "LECTEUR" => "Claude", _ => "cle" });
        Assert.False(options.ClaudeActif);
        Assert.Null(options.CleApi);
    }

    [Fact]
    public void Le_modele_est_reglable()
    {
        Assert.Equal("claude-haiku-5-5", Options("Claude", "cle").Modele);
        Assert.Equal("autre", Options("Claude", "cle", "autre").Modele);
    }

    [Fact]
    public void Un_lecteur_inconnu_est_refuse_et_la_cle_n_est_jamais_affichee()
    {
        Assert.Throws<InvalidOperationException>(() => Options("Gemini", "cle"));
        Assert.DoesNotContain("ma-cle", Options("Claude", "ma-cle").ToString());
    }

    /// <summary>Répond comme l'API d'Anthropic, avec une facture simulée.</summary>
    private sealed class ClaudeSimule(string facture, HttpStatusCode code = HttpStatusCode.OK) : HttpMessageHandler
    {
        public int Appels { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            Appels++;
            var corps = new JsonObject
            {
                ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = facture }),
                ["stop_reason"] = "end_turn"
            };
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(corps.ToJsonString()) });
        }
    }

    private static Task<FactureLue> LireAsync(string? choix, ClaudeSimule claude, byte[] contenu, string type = "application/pdf") =>
        FabriqueLecteur.Creer(
                Options(choix, "cle"),
                new HttpClient(claude) { BaseAddress = new Uri("http://claude/") },
                NullLoggerFactory.Instance)
            .LireAsync(new Document(contenu, type), default);

    private const string Reponse = """
        {"fournisseur":"INFORMATIQUE BOREALE","numero":"INV-7781","date":"2026-03-04","numeroBonCommande":"BC-2026-009",
         "montantHt":5290,"montantTva":1058,"montantTtc":6348}
        """;

    [Fact]
    public async Task Avec_Local_rien_n_est_envoye_meme_si_la_cle_existe()
    {
        var claude = new ClaudeSimule(Reponse);

        Assert.Equal(FactureLue.Vide, await LireAsync("Local", claude, [1], "image/png"));
        Assert.Null((await LireAsync(null, claude, FaussesFactures.Lire(21))).Numero);

        Assert.Equal(0, claude.Appels);
    }

    [Fact]
    public async Task Avec_Claude_un_PDF_lu_en_entier_n_est_pas_envoye()
    {
        var claude = new ClaudeSimule(Reponse);
        Assert.Equal("PL-2026-0158", (await LireAsync("Claude", claude, FaussesFactures.Lire(2))).Numero);
        // Celle-ci n'a pas de bon de commande, qui n'est pas obligatoire.
        Assert.Null((await LireAsync("Claude", claude, FaussesFactures.Lire(9))).NumeroBonCommande);
        Assert.Equal(0, claude.Appels);
    }

    [Fact]
    public async Task Avec_Claude_un_PDF_incomplet_est_complete()
    {
        var claude = new ClaudeSimule(Reponse.Replace("INFORMATIQUE BOREALE", "INFORMATIQUE BORÉALE"));

        var lue = await LireAsync("Claude", claude, FaussesFactures.Lire(21));

        Assert.Equal(1, claude.Appels);
        Assert.Equal(
            new FactureLue
            {
                Fournisseur = "Informatique Boréale", Numero = "INV-7781", Date = new DateOnly(2026, 3, 4),
                NumeroBonCommande = "BC-2026-009", MontantHt = 5290m, MontantTva = 1058m, MontantTtc = 6348m
            },
            lue);
    }

    [Fact]
    public async Task Avec_Claude_un_scan_est_envoye()
    {
        var claude = new ClaudeSimule(Reponse);
        Assert.Equal("INV-7781", (await LireAsync("Claude", claude, FaussesFactures.Lire(4))).Numero);
        Assert.Equal(1, claude.Appels);
    }

    [Fact]
    public async Task Si_Claude_est_en_panne_la_lecture_echoue_au_lieu_de_passer_pour_illisible() =>
        await Assert.ThrowsAsync<LectureImpossibleException>(() => LireAsync(
            "Claude", new ClaudeSimule(Reponse, HttpStatusCode.InternalServerError), FaussesFactures.Lire(21)));

    [Fact]
    public void En_cas_de_contradiction_chaque_champ_concerne_reste_vide()
    {
        var local = new FactureLue
        {
            Fournisseur = "Dupont", Numero = "FA-1", Date = new DateOnly(2026, 3, 1),
            NumeroBonCommande = "BC-1", MontantHt = 100m, MontantTva = 20m, MontantTtc = 120m
        };
        var different = new FactureLue
        {
            Fournisseur = "Durand", Numero = "FA1", Date = new DateOnly(2026, 1, 3),
            NumeroBonCommande = "BC-2", MontantHt = 10m, MontantTva = 2m, MontantTtc = 12m
        };

        Assert.Equal(FactureLue.Vide, LecteurPrincipal.Fusionner(local, different));
        Assert.Equal(local, LecteurPrincipal.Fusionner(local, FactureLue.Vide));
        Assert.Equal(local, LecteurPrincipal.Fusionner(FactureLue.Vide, local));
        Assert.Equal(local, LecteurPrincipal.Fusionner(local, local with { Fournisseur = "DUPONT", Numero = "fa -1" }));
        Assert.Equal(local with { MontantTtc = null },
            LecteurPrincipal.Fusionner(local, local with { MontantTtc = 121m }));
    }
}
