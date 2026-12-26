using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Factures.Application;
using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Infrastructure.Lecture;

/// <summary>
/// Appelle Lecture.Api : POST /lectures avec le fichier dans le corps. Un document illisible n'est pas
/// une panne : le service répond 200 avec des champs vides. Toute autre réponse est une panne.
/// </summary>
public sealed class LectureClient(HttpClient http) : ILectureClient
{
    private sealed record Reponse(
        string? Fournisseur, string? Numero, DateOnly? Date, string? NumeroBonCommande,
        decimal? MontantHt, decimal? MontantTva, decimal? MontantTtc);

    public async Task<DonneesFacture> LireAsync(byte[] contenu, string typeContenu, CancellationToken ct)
    {
        try
        {
            using var corps = new ByteArrayContent(contenu);
            corps.Headers.ContentType = new MediaTypeHeaderValue(typeContenu);
            using var reponse = await http.PostAsync("lectures", corps, ct);
            reponse.EnsureSuccessStatusCode();
            var lu = await reponse.Content.ReadFromJsonAsync<Reponse>(ct)
                ?? throw new JsonException("Réponse vide.");
            return Convertir(lu);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException
                                  || (e is OperationCanceledException && !ct.IsCancellationRequested))
        {
            // Le dernier cas est un délai dépassé, à ne pas confondre avec une annulation par l'utilisateur.
            throw new LectureIndisponibleException(
                "Le service de lecture ne répond pas. La facture n'a pas été enregistrée : réessayez plus tard.", e);
        }
    }

    private static DonneesFacture Convertir(Reponse lu) => new()
    {
        Fournisseur = OuNull(() => Saisie.Texte(lu.Fournisseur)),
        Numero = OuNull(() => Saisie.Texte(lu.Numero)),
        Date = lu.Date,
        NumeroBonCommande = OuNull(() => Saisie.Texte(lu.NumeroBonCommande)),
        MontantHt = OuNull(() => Saisie.Montant(lu.MontantHt)),
        MontantTva = OuNull(() => Saisie.Montant(lu.MontantTva)),
        MontantTtc = OuNull(() => Saisie.Montant(lu.MontantTtc))
    };

    /// <summary>Une valeur lue mais impossible (texte sans fin, trois décimales) compte comme illisible.</summary>
    private static T? OuNull<T>(Func<T?> lire)
    {
        try
        {
            return lire();
        }
        catch (RegleMetierException)
        {
            return default;
        }
    }
}
