using System.Net;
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

    private sealed class ServeurInterdit : HttpMessageHandler
    {
        public int Appels { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            Appels++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }
    }

    [Fact]
    public async Task Seuls_les_documents_sans_texte_sont_envoyes_a_Claude()
    {
        var serveur = new ServeurInterdit();
        var http = new HttpClient(serveur) { BaseAddress = new Uri("http://claude/") };
        var pdfAvecTexte = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        var police = pdfAvecTexte.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.Helvetica);
        pdfAvecTexte.AddPage(UglyToad.PdfPig.Content.PageSize.A4)
            .AddText("Bonjour", 12, new UglyToad.PdfPig.Core.PdfPoint(50, 700), police);
        var texte = new Document(pdfAvecTexte.Build(), "application/pdf");
        var photo = new Document([1], "image/png");

        var avecClaude = FabriqueLecteur.Creer(Options("Claude", "cle"), http, NullLoggerFactory.Instance);
        await avecClaude.LireAsync(texte, default);
        Assert.Equal(0, serveur.Appels);
        await Assert.ThrowsAsync<LectureImpossibleException>(() => avecClaude.LireAsync(photo, default));
        Assert.Equal(1, serveur.Appels);

        var sansChoix = FabriqueLecteur.Creer(Options(null, "cle"), http, NullLoggerFactory.Instance);
        Assert.Equal(FactureLue.Vide, await sansChoix.LireAsync(photo, default));
        Assert.Equal(1, serveur.Appels);
    }
}
