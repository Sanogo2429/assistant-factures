using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Factures.Infrastructure;

namespace Factures.Api.Tests;

[Collection(CollectionApi.Nom)]
public class RoutesTests
{
    private static readonly byte[] Pdf = [.. "%PDF-1.7 contenu"u8];
    private readonly ApiDemarree _api;
    private readonly HttpClient _http;

    public RoutesTests(ApiDemarree api)
    {
        _api = api;
        _http = api.Client;
        _api.LectureEnPanne = false;
    }

    // --- Outils

    private static JsonObject Lu(string? fournisseur = "Dupont SARL") => new()
    {
        ["fournisseur"] = fournisseur,
        ["numero"] = $"FA-{Guid.NewGuid():N}",
        ["date"] = "2026-03-01",
        ["numeroBonCommande"] = null,
        ["montantHt"] = 100.00m,
        ["montantTva"] = 20.00m,
        ["montantTtc"] = 120.00m
    };

    internal static MultipartFormDataContent Formulaire(byte[] contenu, string nom = "facture.pdf")
    {
        var fichier = new ByteArrayContent(contenu);
        // Type volontairement faux : l'API ne doit pas s'y fier.
        fichier.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent { { fichier, "fichier", nom } };
    }

    /// <summary>Un contenu différent à chaque appel : deux fichiers identiques déclenchent une alerte.</summary>
    internal static byte[] NouveauPdf() => [.. Pdf, .. Guid.NewGuid().ToByteArray()];

    private async Task<JsonNode> DeposerAsync(JsonObject? lu = null, string nom = "facture.pdf", byte[]? contenu = null)
    {
        _api.ReponseLecture = lu ?? Lu();
        var reponse = await _http.PostAsync("/api/factures", Formulaire(contenu ?? NouveauPdf(), nom));
        Assert.Equal(HttpStatusCode.Created, reponse.StatusCode);
        var facture = await JsonAsync(reponse);
        Assert.EndsWith($"/api/factures/{facture["id"]}", reponse.Headers.Location!.ToString());
        return facture;
    }

    private Task<HttpResponseMessage> DeciderAsync(JsonNode facture, string decision, string? motif) =>
        _http.PostAsJsonAsync($"/api/factures/{facture["id"]}/{decision}",
            new { version = facture["version"]!.GetValue<uint>(), motif });

    private static async Task<JsonNode> JsonAsync(HttpResponseMessage reponse) =>
        JsonNode.Parse(await reponse.Content.ReadAsStringAsync())!;

    private static string[] TypesAlertes(JsonNode facture) =>
        [.. facture["alertes"]!.AsArray().Select(a => a!["type"]!.GetValue<string>())];

    private static async Task<JsonNode> ProblemeAsync(HttpResponseMessage reponse, HttpStatusCode attendu, string titre)
    {
        var texte = await reponse.Content.ReadAsStringAsync();
        Assert.True(attendu == reponse.StatusCode, $"{reponse.StatusCode} : {texte}");
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType!.MediaType);
        foreach (var indice in new[] { "Exception", "System.", "   at ", "Npgsql", "JSON", "traceId", "secret" })
        {
            Assert.DoesNotContain(indice, texte);
        }
        var probleme = JsonNode.Parse(texte)!;
        Assert.Equal(titre, probleme["title"]!.GetValue<string>());
        Assert.Equal((int)attendu, probleme["status"]!.GetValue<int>());
        return probleme;
    }

    private static string Detail(JsonNode probleme) => probleme["detail"]!.GetValue<string>();

    // --- Parcours normal

    [Fact]
    public async Task Deposer_puis_relire_la_facture_et_son_document()
    {
        var pdf = NouveauPdf();
        var deposee = await DeposerAsync(contenu: pdf);

        var relue = await JsonAsync(await _http.GetAsync($"/api/factures/{deposee["id"]}"));
        Assert.True(JsonNode.DeepEquals(deposee, relue));
        Assert.Equal("AVerifier", relue["statut"]!.GetValue<string>());
        Assert.Equal(["BonAbsent"], TypesAlertes(relue));

        var document = await _http.GetAsync($"/api/factures/{deposee["id"]}/document");
        Assert.Equal(pdf, await document.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/pdf", document.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", document.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Corriger_puis_valider_puis_lister()
    {
        var facture = await DeposerAsync(Lu(fournisseur: null));
        var donnees = facture["donnees"]!.DeepClone();
        donnees["fournisseur"] = "Durand SA";

        var reponse = await _http.PutAsJsonAsync($"/api/factures/{facture["id"]}",
            new JsonObject { ["version"] = facture["version"]!.DeepClone(), ["donnees"] = donnees });
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var corrigee = await JsonAsync(reponse);
        Assert.Equal("Durand SA", corrigee["donnees"]!["fournisseur"]!.GetValue<string>());

        var validee = await DeciderAsync(corrigee, "validation", "Achat sans bon");
        Assert.Equal(HttpStatusCode.OK, validee.StatusCode);
        Assert.Equal("Validee", (await JsonAsync(validee))["statut"]!.GetValue<string>());

        var id = facture["id"]!.GetValue<string>();
        Assert.Contains(id, await _http.GetStringAsync("/api/factures?statut=Validee"));
        Assert.DoesNotContain(id, await _http.GetStringAsync("/api/factures?statut=AVerifier"));
    }

    [Fact]
    public async Task Rejeter_une_facture()
    {
        var reponse = await DeciderAsync(await DeposerAsync(), "rejet", "Erreur de destinataire");
        Assert.Equal("Rejetee", (await JsonAsync(reponse))["statut"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("=")]
    [InlineData("+")]
    [InlineData("-")]
    [InlineData("@")]
    public async Task L_export_neutralise_les_formules_et_ne_contient_que_les_validees(string debut)
    {
        var piege = $"{debut}{Guid.NewGuid():N}";
        var validee = await DeposerAsync(Lu(piege));
        await DeciderAsync(validee, "validation", "Sans bon");
        var enAttente = await DeposerAsync();

        var reponse = await _http.GetAsync("/api/factures/export");

        Assert.Equal("text/csv", reponse.Content.Headers.ContentType!.MediaType);
        Assert.EndsWith(".csv", reponse.Content.Headers.ContentDisposition!.FileName);
        var csv = await reponse.Content.ReadAsStringAsync();
        Assert.Contains($"\n'{piege};", csv);
        Assert.DoesNotContain($"\n{piege}", csv);
        Assert.DoesNotContain(enAttente["donnees"]!["numero"]!.GetValue<string>(), csv);
    }

    [Fact]
    public async Task Importer_des_bons_puis_les_lister()
    {
        var numero = $"BC-{Guid.NewGuid():N}";
        var csv = Encoding.UTF8.GetBytes($"numero;fournisseur;montant_ht\n{numero};Dupont SARL;100");

        var resultat = await JsonAsync(await _http.PostAsync("/api/bons-commande/import", Formulaire(csv, "bons.csv")));

        Assert.Equal(1, resultat["ajoutes"]!.GetValue<int>());
        Assert.Contains(numero, await _http.GetStringAsync("/api/bons-commande"));
        var lu = Lu();
        lu["numeroBonCommande"] = numero;
        Assert.Empty(TypesAlertes(await DeposerAsync(lu)));
    }

    // --- Erreurs

    [Fact]
    public async Task Fichier_refuse_400()
    {
        var faux = await _http.PostAsync("/api/factures", Formulaire([.. "MZ programme"u8], "facture.pdf"));
        Assert.Contains("n'est pas un PDF", Detail(await ProblemeAsync(faux, HttpStatusCode.BadRequest, "Donnée invalide")));

        var absent = await _http.PostAsync("/api/factures", new MultipartFormDataContent { { new StringContent("x"), "autre" } });
        await ProblemeAsync(absent, HttpStatusCode.BadRequest, "Donnée invalide");
    }

    [Theory]
    [InlineData(10 * 1024 * 1024 + 1)]
    [InlineData(20 * 1024 * 1024)]
    public async Task Fichier_trop_gros_400(int taille)
    {
        var gros = new byte[taille];
        Pdf.CopyTo(gros, 0);
        var reponse = await _http.PostAsync("/api/factures", Formulaire(gros));
        Assert.Contains("10 Mo", Detail(await ProblemeAsync(reponse, HttpStatusCode.BadRequest, "Donnée invalide")));
    }

    [Fact]
    public async Task Le_nom_du_fichier_ne_sert_jamais_de_chemin()
    {
        var facture = await DeposerAsync(nom: "../../../../pirate.pdf");

        Assert.Equal("pirate.pdf", facture["nomFichier"]!.GetValue<string>());
        Assert.All(Directory.GetFiles(_api.DossierDocuments),
            f => Assert.True(Guid.TryParseExact(Path.GetFileName(f), "N", out _), f));
        Assert.Empty(Directory.GetFiles(Path.GetTempPath(), "pirate.pdf"));
    }

    [Fact]
    public async Task Validation_refusee_400()
    {
        var sansMotif = await DeciderAsync(await DeposerAsync(), "validation", null);
        Assert.Contains("motif", Detail(await ProblemeAsync(sansMotif, HttpStatusCode.BadRequest, "Donnée invalide")));

        var incomplete = await DeciderAsync(await DeposerAsync(Lu(fournisseur: null)), "validation", "Motif");
        Assert.Contains("Complétez", Detail(await ProblemeAsync(incomplete, HttpStatusCode.BadRequest, "Donnée invalide")));

        var rejet = await DeciderAsync(await DeposerAsync(), "rejet", " ");
        await ProblemeAsync(rejet, HttpStatusCode.BadRequest, "Donnée invalide");
    }

    [Theory]
    [InlineData("""{"version":1,"donnees":{"date":"31/02/2026"}}""", "donnees.date")]
    [InlineData("""{"version":1,"donnees":{"montantHt":"abc"}}""", "donnees.montantHt")]
    [InlineData("""{"donnees":{}}""", null)]
    [InlineData("""{"version":1}""", "Donnees")]
    [InlineData("pas du json", null)]
    public async Task Requete_mal_formee_400_avec_le_champ_en_cause(string corps, string? champ)
    {
        var reponse = await _http.PutAsync($"/api/factures/{Guid.NewGuid()}",
            new StringContent(corps, Encoding.UTF8, "application/json"));

        var probleme = await ProblemeAsync(reponse, HttpStatusCode.BadRequest, "Donnée invalide");

        if (champ is not null)
        {
            Assert.Contains(champ, probleme["champs"]!.AsArray().Select(c => c!.GetValue<string>()));
        }
    }

    [Fact]
    public async Task Statut_inconnu_dans_la_liste_400() =>
        await ProblemeAsync(await _http.GetAsync("/api/factures?statut=Nimporte"), HttpStatusCode.BadRequest, "Donnée invalide");

    [Fact]
    public async Task Import_invalide_400_avec_les_lignes_en_erreur()
    {
        var csv = Encoding.UTF8.GetBytes("numero;fournisseur;montant_ht\nBC-1;Dupont;abc");
        var reponse = await _http.PostAsync("/api/bons-commande/import", Formulaire(csv, "bons.csv"));
        var probleme = await ProblemeAsync(reponse, HttpStatusCode.BadRequest, "Donnée invalide");
        Assert.StartsWith("Ligne 2", probleme["erreurs"]![0]!.GetValue<string>());
    }

    [Fact]
    public async Task Introuvable_404()
    {
        var id = Guid.NewGuid();
        await ProblemeAsync(await _http.GetAsync($"/api/factures/{id}"), HttpStatusCode.NotFound, "Introuvable");
        await ProblemeAsync(await _http.GetAsync($"/api/factures/{id}/document"), HttpStatusCode.NotFound, "Introuvable");
        await ProblemeAsync(await _http.GetAsync("/api/nimporte"), HttpStatusCode.NotFound, "Introuvable");
    }

    [Fact]
    public async Task Modifiee_par_quelqu_un_d_autre_409()
    {
        var facture = await DeposerAsync();
        var corps = new JsonObject
        {
            ["version"] = facture["version"]!.DeepClone(),
            ["donnees"] = new JsonObject { ["fournisseur"] = "Alice" }
        };
        Assert.Equal(HttpStatusCode.OK, (await _http.PutAsJsonAsync($"/api/factures/{facture["id"]}", corps)).StatusCode);

        var reponse = await _http.PutAsJsonAsync($"/api/factures/{facture["id"]}", corps);

        Assert.Contains("quelqu'un d'autre",
            Detail(await ProblemeAsync(reponse, HttpStatusCode.Conflict, "Modification impossible")));
    }

    [Fact]
    public async Task Deja_traitee_409()
    {
        var rejetee = await JsonAsync(await DeciderAsync(await DeposerAsync(), "rejet", "Erreur"));
        var reponse = await DeciderAsync(rejetee, "validation", "Finalement oui");
        Assert.Contains("déjà été traitée",
            Detail(await ProblemeAsync(reponse, HttpStatusCode.Conflict, "Modification impossible")));
    }

    [Fact]
    public async Task Lecture_en_panne_503_et_rien_n_est_enregistre()
    {
        var avant = await _http.GetStringAsync("/api/factures");
        _api.LectureEnPanne = true;

        var reponse = await _http.PostAsync("/api/factures", Formulaire(Pdf));

        await ProblemeAsync(reponse, HttpStatusCode.ServiceUnavailable, "Lecture indisponible");
        Assert.Equal(avant, await _http.GetStringAsync("/api/factures"));
    }

    // --- Selon l'environnement

    private static async Task<HttpResponseMessage> DemanderCorsAsync(HttpClient http, string origine)
    {
        var requete = new HttpRequestMessage(HttpMethod.Options, "/api/factures");
        requete.Headers.Add("Origin", origine);
        requete.Headers.Add("Access-Control-Request-Method", "PUT");
        return await http.SendAsync(requete);
    }

    [Fact]
    public async Task Hors_developpement_ni_Swagger_ni_CORS()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/swagger/v1/swagger.json")).StatusCode);
        var cors = await DemanderCorsAsync(_http, "http://localhost:5173");
        Assert.False(cors.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task En_developpement_Swagger_bons_de_test_et_CORS_pour_React_seulement()
    {
        using var dev = await _api.DemarrerAsync("Development", async api =>
        {
            await api.Services.AppliquerMigrationsAsync();
            await Program.ChargerBonsDeTestAsync(api);
            // Un second lancement ne recharge rien.
            await Program.ChargerBonsDeTestAsync(api);
        });

        VerifierCodesAnnonces(JsonNode.Parse(await dev.GetStringAsync("/swagger/v1/swagger.json"))!["paths"]!.AsObject());
        Assert.Equal(12, JsonNode.Parse(await dev.GetStringAsync("/api/bons-commande"))!.AsArray().Count);

        var react = await DemanderCorsAsync(dev, "http://localhost:5173");
        Assert.Equal("http://localhost:5173", react.Headers.GetValues("Access-Control-Allow-Origin").Single());
        var autre = await DemanderCorsAsync(dev, "http://site-pirate.example");
        Assert.False(autre.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Base_de_donnees_en_panne_500_sans_detail_technique()
    {
        // Aucune migration : les tables n'existent pas, PostgreSQL renvoie une vraie erreur.
        using var http = await _api.DemarrerAsync("Test", _ => Task.CompletedTask);
        await ProblemeAsync(await http.GetAsync("/api/factures"), HttpStatusCode.InternalServerError, "Erreur du serveur");
    }

    private static void VerifierCodesAnnonces(JsonObject routes)
    {
        var annonces = routes
            .SelectMany(route => route.Value!.AsObject().Select(methode =>
                $"{methode.Key.ToUpperInvariant()} {route.Key} : "
                + string.Join(' ', methode.Value!["responses"]!.AsObject().Select(r => r.Key).Order())))
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "GET /api/bons-commande : 200 500",
                "GET /api/factures : 200 400 500",
                "GET /api/factures/export : 200 500",
                "GET /api/factures/{id} : 200 404 500",
                "GET /api/factures/{id}/document : 200 404 500",
                "POST /api/bons-commande/import : 200 400 409 500",
                "POST /api/factures : 201 400 409 500 503",
                "POST /api/factures/{id}/rejet : 200 400 404 409 500",
                "POST /api/factures/{id}/validation : 200 400 404 409 500",
                "PUT /api/factures/{id} : 200 400 404 409 500"
            ],
            annonces);
    }
}
