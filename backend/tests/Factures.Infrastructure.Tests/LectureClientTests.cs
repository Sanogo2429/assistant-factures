using System.Net;
using System.Text;
using Factures.Application;
using Factures.Domain;
using Factures.Infrastructure.Lecture;

namespace Factures.Infrastructure.Tests;

public class LectureClientTests
{
    private sealed class FauxServeur(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> repondre)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct) =>
            repondre(requete, ct);
    }

    private static LectureClient Client(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> repondre, TimeSpan? delai = null) =>
        new(new HttpClient(new FauxServeur(repondre))
        {
            BaseAddress = new Uri("http://lecture/"),
            Timeout = delai ?? TimeSpan.FromSeconds(30)
        });

    private static LectureClient ClientQuiRepond(string json, HttpStatusCode code = HttpStatusCode.OK) =>
        Client((_, _) => Task.FromResult(new HttpResponseMessage(code)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        }));

    private static Task<DonneesFacture> LireAsync(LectureClient client, CancellationToken ct = default) =>
        client.LireAsync([1, 2, 3], "image/png", ct);

    [Fact]
    public async Task Le_fichier_est_envoye_avec_son_type_et_la_reponse_est_convertie()
    {
        var client = Client(async (requete, ct) =>
        {
            Assert.Equal(HttpMethod.Post, requete.Method);
            Assert.Equal("http://lecture/lectures", requete.RequestUri!.ToString());
            Assert.Equal("image/png", requete.Content!.Headers.ContentType!.MediaType);
            Assert.Equal([1, 2, 3], await requete.Content.ReadAsByteArrayAsync(ct));
            return new HttpResponseMessage
            {
                Content = new StringContent("""
                    {"fournisseur":"Dupont","numero":"FA-1","date":"2026-03-01","numeroBonCommande":"BC-1",
                     "montantHt":100.10,"montantTva":20.02,"montantTtc":120.12}
                    """, Encoding.UTF8, "application/json")
            };
        });

        Assert.Equal(
            new DonneesFacture
            {
                Fournisseur = "Dupont", Numero = "FA-1", Date = new DateOnly(2026, 3, 1), NumeroBonCommande = "BC-1",
                MontantHt = 100.10m, MontantTva = 20.02m, MontantTtc = 120.12m
            },
            await LireAsync(client));
    }

    [Fact]
    public async Task Un_document_illisible_donne_des_champs_vides_et_pas_une_panne() =>
        Assert.Equal(new DonneesFacture(), await LireAsync(ClientQuiRepond("""{"fournisseur":null}""")));

    [Fact]
    public async Task Une_valeur_impossible_compte_comme_illisible_sans_perdre_les_autres()
    {
        var json = $$"""{"fournisseur":"{{new string('x', 500)}}","numero":"FA-1","montantHt":10.123}""";
        Assert.Equal(new DonneesFacture { Numero = "FA-1" }, await LireAsync(ClientQuiRepond(json)));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "pas du json")]
    [InlineData(HttpStatusCode.OK, "null")]
    public async Task Une_reponse_anormale_est_une_panne(HttpStatusCode code, string corps) =>
        await Assert.ThrowsAsync<LectureIndisponibleException>(() => LireAsync(ClientQuiRepond(corps, code)));

    [Fact]
    public async Task Un_service_arrete_ou_trop_lent_est_une_panne()
    {
        await Assert.ThrowsAsync<LectureIndisponibleException>(
            () => LireAsync(Client((_, _) => throw new HttpRequestException("Connexion refusée"))));

        var tropLent = Client(Attendre, delai: TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAsync<LectureIndisponibleException>(() => LireAsync(tropLent));
    }

    [Fact]
    public async Task Une_annulation_par_l_utilisateur_n_est_pas_une_panne()
    {
        using var annulation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LireAsync(Client(Attendre), annulation.Token));
    }

    private static async Task<HttpResponseMessage> Attendre(HttpRequestMessage requete, CancellationToken ct)
    {
        await Task.Delay(Timeout.Infinite, ct);
        return new HttpResponseMessage();
    }
}
