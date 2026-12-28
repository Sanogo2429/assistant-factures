using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Factures.Infrastructure;
using Factures.Infrastructure.Persistance;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Factures.Api.Tests;

/// <summary>Une API démarrée avec DEMO=true, partagée par les tests de cette classe.</summary>
public sealed class DemoDemarree : IAsyncLifetime
{
    public ApiDemarree Serveurs { get; } = new();
    public WebApplication Api { get; private set; } = null!;
    public Uri Adresse { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Serveurs.InitializeAsync();
        using var http = await Serveurs.DemarrerAsync("Production", app =>
        {
            Api = app;
            return app.Services.AppliquerMigrationsAsync();
        }, "--DEMO=true", $"--Demo:Dossier={DossierExemples()}");
        Adresse = http.BaseAddress!;
    }

    public Task DisposeAsync() => Serveurs.DisposeAsync();

    public Visiteur NouveauVisiteur() => new(this);

    public async Task SqlAsync(FormattableString sql)
    {
        await using var portee = Api.Services.CreateAsyncScope();
        await portee.ServiceProvider.GetRequiredService<FacturesDbContext>().Database.ExecuteSqlAsync(sql);
    }

    public async Task<int> CompterAsync(FormattableString sql)
    {
        await using var portee = Api.Services.CreateAsyncScope();
        return await portee.ServiceProvider.GetRequiredService<FacturesDbContext>().Database
            .SqlQuery<int>(sql).SingleAsync();
    }

    private static string DossierExemples()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (Directory.Exists(Path.Combine(d.FullName, "donnees-test")))
            {
                return Path.Combine(d.FullName, "donnees-test");
            }
        }
        throw new InvalidOperationException("Dossier donnees-test introuvable.");
    }
}

/// <summary>Un navigateur : son cookie et sa propre adresse. Le cookie, réservé à HTTPS, est géré à la main.</summary>
public sealed class Visiteur(DemoDemarree demo)
{
    private readonly HttpClient _http = new(new HttpClientHandler { UseCookies = false }) { BaseAddress = demo.Adresse };
    private readonly string _adresse = new IPAddress(Guid.NewGuid().ToByteArray()).ToString();

    public string? Cookie { get; set; }
    public string? DernierSetCookie { get; private set; }

    public async Task<HttpResponseMessage> EnvoyerAsync(string methode, string chemin, HttpContent? corps = null)
    {
        var requete = new HttpRequestMessage(new HttpMethod(methode), chemin) { Content = corps };
        requete.Headers.Add("X-Forwarded-For", _adresse);
        if (Cookie is not null)
        {
            requete.Headers.Add("Cookie", Cookie);
        }
        var reponse = await _http.SendAsync(requete);
        if (reponse.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            DernierSetCookie = cookies.Single();
            Cookie = DernierSetCookie.Split(';')[0];
        }
        return reponse;
    }

    public Task<HttpResponseMessage> EnvoyerAsync(string methode, string chemin, object corps) =>
        EnvoyerAsync(methode, chemin, JsonContent.Create(corps));

    public async Task<JsonNode> JsonAsync(string methode, string chemin, object? corps = null)
    {
        var reponse = await EnvoyerAsync(methode, chemin, corps is null ? null : JsonContent.Create(corps));
        var texte = await reponse.Content.ReadAsStringAsync();
        Assert.True(reponse.IsSuccessStatusCode, $"{reponse.StatusCode} : {texte}");
        return JsonNode.Parse(texte)!;
    }

    public Task<JsonNode> OuvrirAsync() => JsonAsync("POST", "/api/demo/espace");
    public Task<JsonNode> DeposerAsync(string exemple = "Correcte") => JsonAsync("POST", "/api/demo/factures", new { exemple });
}

public class DemoTests(DemoDemarree demo) : IClassFixture<DemoDemarree>
{
    private async Task<Visiteur> VisiteurAsync(string fournisseur = "Dupont SARL")
    {
        demo.Serveurs.ReponseLecture = new JsonObject
        {
            ["fournisseur"] = fournisseur, ["numero"] = "FA-1", ["date"] = "2026-03-01", ["numeroBonCommande"] = null,
            ["montantHt"] = 100m, ["montantTva"] = 20m, ["montantTtc"] = 120m
        };
        var visiteur = demo.NouveauVisiteur();
        await visiteur.OuvrirAsync();
        return visiteur;
    }

    /// <summary>Toutes les routes, avec l'identifiant d'une facture. Le test suivant vérifie qu'il n'en manque aucune.</summary>
    private static (string Methode, string Route, object? Corps)[] Routes(uint version) =>
    [
        ("GET", "api/factures", null),
        ("GET", "api/factures/export", null),
        ("GET", "api/factures/{id:guid}", null),
        ("GET", "api/factures/{id:guid}/document", null),
        ("PUT", "api/factures/{id:guid}", new { version, donnees = new { fournisseur = "Pirate" } }),
        ("POST", "api/factures/{id:guid}/validation", new { version, motif = "Pirate" }),
        ("POST", "api/factures/{id:guid}/rejet", new { version, motif = "Pirate" }),
        ("POST", "api/factures", new { }),
        ("GET", "api/bons-commande", null),
        ("POST", "api/bons-commande/import", new { }),
        ("POST", "api/demo/factures", new { exemple = "Correcte" }),
        ("POST", "api/demo/espace", null),
        ("POST", "api/demo/recommencer", null)
    ];

    [Fact]
    public void Aucune_route_n_est_oubliee_par_les_tests_d_isolation()
    {
        var existantes = demo.Api.Services.GetServices<EndpointDataSource>().SelectMany(s => s.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .Select(e => $"{e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single()} {e.RoutePattern.RawText}");

        Assert.Equal(existantes.Distinct().Order(), Routes(0).Select(r => $"{r.Methode} {r.Route}").Order());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("__Host-espace-demo=")]
    [InlineData("__Host-espace-demo=0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("__Host-espace-demo=00000000-0000-0000-0000-000000000000")]
    public async Task Sans_espace_valable_tout_est_refuse(string? cookie)
    {
        foreach (var (methode, route, corps) in Routes(1).Where(r => r.Route is not ("api/demo/espace" or "api/demo/recommencer")))
        {
            var inconnu = demo.NouveauVisiteur();
            inconnu.Cookie = cookie;
            var reponse = await inconnu.EnvoyerAsync(methode, "/" + route.Replace("{id:guid}", Guid.NewGuid().ToString()),
                corps is null ? null : JsonContent.Create(corps));
            Assert.True(reponse.StatusCode == HttpStatusCode.Unauthorized, $"{methode} {route} : {reponse.StatusCode}");
            Assert.Null(inconnu.DernierSetCookie);
        }
    }

    [Fact]
    public async Task Un_visiteur_ne_voit_et_ne_modifie_rien_chez_un_autre()
    {
        var alice = await VisiteurAsync("SECRET-ALICE");
        var facture = await alice.DeposerAsync();
        var validee = await alice.DeposerAsync("CalculFaux");
        await alice.JsonAsync("POST", $"/api/factures/{validee["id"]}/validation", new { version = Version(validee), motif = "Vu" });
        var avant = (await alice.JsonAsync("GET", "/api/factures")).ToJsonString();
        Assert.Contains("SECRET-ALICE", avant);
        Assert.Contains("SECRET-ALICE", await TexteAsync(alice, "/api/factures/export"));
        Assert.Equal(HttpStatusCode.OK, (await alice.EnvoyerAsync("GET", $"/api/factures/{facture["id"]}/document")).StatusCode);

        var bob = await VisiteurAsync("BOB");
        foreach (var id in new[] { facture["id"]!, validee["id"]! })
        {
            foreach (var (methode, route, corps) in Routes(Version(facture)))
            {
                var reponse = await bob.EnvoyerAsync(methode, "/" + route.Replace("{id:guid}", id.ToString()),
                    corps is null ? null : JsonContent.Create(corps));
                Assert.DoesNotContain("SECRET-ALICE", await reponse.Content.ReadAsStringAsync());
                Assert.True(reponse.Headers.CacheControl is { NoStore: true }, route);
                if (route.Contains("{id"))
                {
                    Assert.True(reponse.StatusCode == HttpStatusCode.NotFound, $"{methode} {route} : {reponse.StatusCode}");
                }
            }
        }

        // Rien n'a changé chez Alice, même après le « Recommencer » de Bob. Ses doublons à lui ne comptent pas chez elle.
        Assert.Equal(avant, (await alice.JsonAsync("GET", "/api/factures")).ToJsonString());
        Assert.Equal(12, (await alice.JsonAsync("GET", "/api/bons-commande")).AsArray().Count);
    }

    [Fact]
    public async Task Le_meme_exemple_chez_deux_visiteurs_n_est_pas_un_doublon()
    {
        var alice = await VisiteurAsync();
        await alice.DeposerAsync();
        var bob = await VisiteurAsync();
        Assert.Equal(["BonAbsent"], Alertes(await bob.DeposerAsync()));
        Assert.Equal(["Doublon", "FichierDejaDepose", "BonAbsent"], Alertes(await bob.DeposerAsync()));
    }

    [Fact]
    public async Task L_espace_contient_deja_une_facture_correcte_un_doublon_et_un_calcul_faux()
    {
        // La lecture est en panne : l'ouverture n'en dépend pas.
        demo.Serveurs.LectureEnPanne = true;
        var visiteur = demo.NouveauVisiteur();
        try
        {
            await visiteur.OuvrirAsync();
        }
        finally
        {
            demo.Serveurs.LectureEnPanne = false;
        }
        Assert.Equal(Initiales, await FacturesAsync(visiteur));

        // Revenir sur la page ne les ajoute pas une seconde fois.
        await visiteur.OuvrirAsync();
        Assert.Equal(Initiales, await FacturesAsync(visiteur));
    }

    [Fact]
    public async Task Doublon_depose_les_deux_exemplaires()
    {
        var visiteur = await VisiteurAsync();
        Assert.Contains("Doublon", Alertes(await visiteur.DeposerAsync("Doublon")));
        var factures = (await visiteur.JsonAsync("GET", "/api/factures")).AsArray()
            .Where(f => f!["numero"]!.GetValue<string>() == "FA-1").ToList();
        Assert.Equal(2, factures.Count);
        Assert.All(factures, f => Assert.Contains("Doublon", Alertes(f!)));
    }

    [Fact]
    public async Task Aucun_fichier_personnel_n_est_accepte()
    {
        var visiteur = await VisiteurAsync();
        foreach (var route in new[] { "/api/factures", "/api/bons-commande/import" })
        {
            var reponse = await visiteur.EnvoyerAsync("POST", route, RoutesTests.Formulaire(RoutesTests.NouveauPdf()));
            Assert.Equal(HttpStatusCode.Forbidden, reponse.StatusCode);
            Assert.Contains("aucun fichier personnel", await reponse.Content.ReadAsStringAsync());
        }
        Assert.Equal(Initiales, await FacturesAsync(visiteur));
        var inconnu = await visiteur.EnvoyerAsync("POST", "/api/demo/factures", new { exemple = "../../.env" });
        Assert.Equal(HttpStatusCode.BadRequest, inconnu.StatusCode);
    }

    [Fact]
    public async Task Le_cookie_est_protege_et_garde_le_meme_espace()
    {
        var visiteur = await VisiteurAsync();
        var cookie = visiteur.Cookie;
        foreach (var attribut in new[] { "secure", "httponly", "samesite=lax", "path=/", "expires=" })
        {
            Assert.Contains(attribut, visiteur.DernierSetCookie!.ToLowerInvariant());
        }
        Assert.DoesNotContain("domain", visiteur.DernierSetCookie!.ToLowerInvariant());

        await visiteur.DeposerAsync();
        await visiteur.OuvrirAsync();
        Assert.Equal(cookie, visiteur.Cookie);
        Assert.Equal(Initiales.Length + 1, (await FacturesAsync(visiteur)).Length);
        Assert.Equal(0, await demo.CompterAsync(
            $"select count(*)::int as \"Value\" from espaces_demo where id::text like '%' || {cookie![^8..]} || '%'"));
    }

    [Fact]
    public async Task Recommencer_revient_a_l_etat_de_depart_et_l_ancien_cookie_ne_marche_plus()
    {
        var visiteur = await VisiteurAsync();
        await visiteur.DeposerAsync();
        var correcte = (await visiteur.JsonAsync("GET", "/api/factures")).AsArray().Single(f => f!["numero"]!.GetValue<string>() == "TV-20260045")!;
        await visiteur.JsonAsync("POST", $"/api/factures/{correcte["id"]}/rejet", new { version = Version(await visiteur.JsonAsync("GET", $"/api/factures/{correcte["id"]}")), motif = "Essai" });
        var ancien = visiteur.Cookie;

        await visiteur.JsonAsync("POST", "/api/demo/recommencer");

        Assert.NotEqual(ancien, visiteur.Cookie);
        Assert.Equal(Initiales, await FacturesAsync(visiteur));
        Assert.Equal(12, (await visiteur.JsonAsync("GET", "/api/bons-commande")).AsArray().Count);
        visiteur.Cookie = ancien;
        Assert.Equal(HttpStatusCode.Unauthorized, (await visiteur.EnvoyerAsync("GET", "/api/factures")).StatusCode);
    }

    [Fact]
    public async Task Apres_24_heures_l_espace_est_ferme_puis_efface()
    {
        var visiteur = await VisiteurAsync("PERIMEE");
        await visiteur.DeposerAsync();
        var autre = await VisiteurAsync("RECENTE");
        await autre.DeposerAsync();
        await demo.SqlAsync($"""
            update espaces_demo set cree_le = now() - interval '24 hours 1 second'
            where id in (select espace_id from factures where fournisseur = 'PERIMEE')
            """);

        Assert.Equal(HttpStatusCode.Unauthorized, (await visiteur.EnvoyerAsync("GET", "/api/factures")).StatusCode);

        // L'arrivée d'un visiteur suffit à déclencher la purge.
        await VisiteurAsync();
        Assert.Equal(0, await demo.CompterAsync($"select count(*)::int as \"Value\" from factures where fournisseur = 'PERIMEE'"));
        Assert.Equal(0, await demo.CompterAsync(
            $"select count(*)::int as \"Value\" from bons_commande b where not exists (select 1 from espaces_demo e where e.id = b.espace_id)"));
        Assert.Equal(Initiales.Length + 1, (await FacturesAsync(autre)).Length);
    }

    [Fact]
    public async Task Le_nombre_de_depots_est_limite_meme_en_parallele()
    {
        var visiteur = await VisiteurAsync();
        var reponses = await Task.WhenAll(Enumerable.Range(0, 24)
            .Select(_ => visiteur.EnvoyerAsync("POST", "/api/demo/factures", new { exemple = "Correcte" })));

        // Des dépôts simultanés du même doublon peuvent se gêner (409), mais ils comptent dans la limite.
        Assert.Equal(20, reponses.Count(r => r.StatusCode is HttpStatusCode.Created or HttpStatusCode.Conflict));
        Assert.Equal(4, reponses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task Le_nombre_de_requetes_est_limite_par_visiteur()
    {
        var bavard = await VisiteurAsync();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 250; i++)
        {
            codes.Add((await bavard.EnvoyerAsync("GET", "/api/bons-commande")).StatusCode);
        }
        Assert.Contains(HttpStatusCode.TooManyRequests, codes);
        Assert.True(codes.Count(c => c == HttpStatusCode.OK) is >= 120 and <= 240);

        var calme = await VisiteurAsync();
        Assert.Equal(HttpStatusCode.OK, (await calme.EnvoyerAsync("GET", "/api/factures")).StatusCode);
    }

    [Fact]
    public async Task Une_meme_adresse_ne_peut_pas_ouvrir_des_espaces_sans_fin()
    {
        var robot = demo.NouveauVisiteur();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 21; i++)
        {
            robot.Cookie = null;
            codes.Add((await robot.EnvoyerAsync("POST", "/api/demo/espace")).StatusCode);
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, codes[^1]);
        Assert.All(codes[..^1], c => Assert.Equal(HttpStatusCode.OK, c));
    }

    [Fact]
    public async Task Un_envoi_volumineux_est_refuse()
    {
        var visiteur = await VisiteurAsync();
        var facture = await visiteur.DeposerAsync();
        var reponse = await visiteur.EnvoyerAsync("POST", $"/api/factures/{facture["id"]}/rejet",
            new { version = Version(facture), motif = new string('a', 100_000) });
        Assert.False(reponse.IsSuccessStatusCode);
        Assert.Equal("AVerifier", (await visiteur.JsonAsync("GET", $"/api/factures/{facture["id"]}"))["statut"]!.GetValue<string>());
    }

    [Fact]
    public async Task L_hebergeur_peut_verifier_que_l_API_vit_sans_cookie()
    {
        var hebergeur = demo.NouveauVisiteur();
        Assert.Equal(HttpStatusCode.OK, (await hebergeur.EnvoyerAsync("GET", "/api/sante")).StatusCode);
    }

    /// <summary>Factures présentes à l'ouverture, avec leurs alertes, de la plus récente à la plus ancienne.</summary>
    private static readonly string[] Initiales =
        ["2026/03451 TotalIncoherent", "2026/0312 Doublon", "2026/0312 Doublon", "TV-20260045 "];

    private static async Task<string[]> FacturesAsync(Visiteur visiteur) =>
        [.. (await visiteur.JsonAsync("GET", "/api/factures")).AsArray()
            .Select(f => $"{f!["numero"]} {string.Join(',', Alertes(f))}")];

    private static uint Version(JsonNode facture) => facture["version"]!.GetValue<uint>();

    private static string[] Alertes(JsonNode facture) =>
        [.. facture["alertes"]!.AsArray().Select(a => a!["type"]!.GetValue<string>())];

    private static async Task<string> TexteAsync(Visiteur visiteur, string chemin) =>
        await (await visiteur.EnvoyerAsync("GET", chemin)).Content.ReadAsStringAsync();
}

[Collection(CollectionApi.Nom)]
public class HorsDemoTests(ApiDemarree api)
{
    [Theory]
    [InlineData("espace")]
    [InlineData("recommencer")]
    [InlineData("factures")]
    public async Task Hors_demo_ces_adresses_n_existent_pas(string route)
    {
        var reponse = await api.Client.PostAsJsonAsync($"/api/demo/{route}", new { exemple = "Correcte" });
        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.False(reponse.Headers.Contains("Set-Cookie"));
    }
}
