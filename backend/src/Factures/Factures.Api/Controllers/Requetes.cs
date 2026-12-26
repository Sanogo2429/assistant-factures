using System.Text.Json.Serialization;
using Factures.Application.Dtos;
using Factures.Application.Services;

namespace Factures.Api.Controllers;

/// <param name="Version">Version reçue avec la facture affichée : évite d'écraser la modification d'un autre.</param>
public sealed record CorrectionRequete([property: JsonRequired] uint Version, DonneesFactureDto Donnees);

/// <param name="Version">Version reçue avec la facture affichée.</param>
/// <param name="Motif">Obligatoire pour rejeter, ou pour valider malgré une alerte.</param>
public sealed record DecisionRequete([property: JsonRequired] uint Version, string? Motif);

internal static class FormFileExtensions
{
    public static async Task<byte[]> LireAsync(this IFormFile fichier, CancellationToken ct)
    {
        FormatFichier.VerifierTaille(fichier.Length);
        var contenu = new byte[fichier.Length];
        await using var flux = fichier.OpenReadStream();
        await flux.ReadExactlyAsync(contenu, ct);
        return contenu;
    }
}
