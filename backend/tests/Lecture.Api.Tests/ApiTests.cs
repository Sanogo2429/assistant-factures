using System.Net;
using Microsoft.AspNetCore.Builder;

namespace Lecture.Api.Tests;

public sealed class ApiTests : IAsyncLifetime
{
    private readonly WebApplication _api = Application.Construire(
        ["--environment=Test", "--urls=http://127.0.0.1:0", "--LECTEUR=Local", "--Logging:LogLevel:Default=None"]);
    private HttpClient _http = null!;

    public async Task InitializeAsync()
    {
        await _api.StartAsync();
        _http = new HttpClient { BaseAddress = new Uri(_api.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _api.DisposeAsync();
    }

    private Task<HttpResponseMessage> EnvoyerAsync(byte[] contenu) =>
        _http.PostAsync("/lectures", new ByteArrayContent(contenu));

    [Fact]
    public async Task Une_image_illisible_donne_200_avec_des_champs_vides()
    {
        var reponse = await EnvoyerAsync([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        // Ce contrat est lu par Factures.Api : les noms des champs ne doivent pas changer.
        Assert.Equal(
            """{"fournisseur":null,"numero":null,"date":null,"numeroBonCommande":null,"montantHt":null,"montantTva":null,"montantTtc":null}""",
            await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_autre_type_de_fichier_est_refuse()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await EnvoyerAsync([.. "MZ"u8])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await EnvoyerAsync([])).StatusCode);
    }

    [Fact]
    public async Task Un_fichier_trop_gros_est_refuse()
    {
        // Le serveur refuse dès l'en-tête, puis coupe. Attendre son accord avant d'envoyer le contenu évite que
        // le client échoue sur la coupure avant d'avoir lu la réponse (vu sous Linux).
        _http.DefaultRequestHeaders.ExpectContinue = true;
        using var reponse = await EnvoyerAsync(new byte[10 * 1024 * 1024 + 1]);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, reponse.StatusCode);
    }
}
