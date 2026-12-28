using System.Security.Cryptography;
using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Domain;

namespace Factures.Application.CasUsage;

public sealed class DeposerFacture(
    ILectureClient lecture,
    IStockageDocuments stockage,
    IFactureRepository factures,
    ControleurFactures controleur,
    IUnitOfWork unitOfWork,
    TimeProvider horloge)
{
    private const int LongueurNomMax = 200;

    public async Task<FactureDetailDto> ExecuterAsync(string nomFichier, byte[] contenu, CancellationToken ct)
    {
        var typeContenu = FormatFichier.Verifier(contenu);

        // Lecture d'abord : si le service ne répond pas, rien n'est enregistré et on peut redéposer.
        var donnees = await lecture.LireAsync(contenu, typeContenu, ct);
        return await EnregistrerAsync(nomFichier, contenu, typeContenu, donnees, ct);
    }

    /// <summary>Pour un document dont les données sont déjà connues : le service de lecture n'est pas appelé.</summary>
    public Task<FactureDetailDto> ExecuterAsync(
        string nomFichier, byte[] contenu, DonneesFacture donnees, CancellationToken ct) =>
        EnregistrerAsync(nomFichier, contenu, FormatFichier.Verifier(contenu), donnees, ct);

    private async Task<FactureDetailDto> EnregistrerAsync(
        string nomFichier, byte[] contenu, string typeContenu, DonneesFacture donnees, CancellationToken ct)
    {
        var cle = await stockage.EnregistrerAsync(contenu, ct);
        try
        {
            var document = new DocumentOrigine(NettoyerNom(nomFichier), typeContenu, cle);
            var empreinte = Convert.ToHexStringLower(SHA256.HashData(contenu));
            var facture = new Facture(donnees, document, empreinte, horloge.GetUtcNow());
            factures.Ajouter(facture);
            await controleur.ActualiserAsync(facture, [], ct);
            await unitOfWork.SaveChangesAsync(ct);
            return FactureDetailDto.Depuis(facture);
        }
        catch
        {
            // Pas de fichier orphelin. L'annulation de la requête ne doit pas empêcher ce nettoyage.
            await stockage.SupprimerAsync(cle, CancellationToken.None);
            throw;
        }
    }

    /// <summary>Le nom vient du navigateur : on retire tout chemin et on limite la longueur.</summary>
    private static string NettoyerNom(string nomFichier)
    {
        var nom = string.Concat(nomFichier[(nomFichier.LastIndexOfAny(['/', '\\']) + 1)..]
            .Where(c => !char.IsControl(c))).Trim();
        return nom.Length switch
        {
            0 => "facture",
            > LongueurNomMax => nom[..LongueurNomMax],
            _ => nom
        };
    }
}
