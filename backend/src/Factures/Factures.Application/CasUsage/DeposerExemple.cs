using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Application.CasUsage;

/// <summary>En démo, remplace le dépôt de fichier : le visiteur choisit une facture fictive.</summary>
public sealed class DeposerExemple(
    IEspacesDemo espaces,
    IEspaceCourant courant,
    IExemplesDemo exemples,
    DeposerFacture deposer,
    ConsulterFactures consulter)
{
    private const string Correcte = "facture-01.pdf";

    public async Task<FactureDetailDto> ExecuterAsync(ExempleDemo exemple, CancellationToken ct)
    {
        if (!await espaces.ReserverDepotAsync(courant.Id, ct))
        {
            throw new LimiteDemoException(
                "Vous avez déposé le maximum de factures pour cette démo. Cliquez sur « Recommencer la démo ».");
        }

        var facture = await DeposerAsync(exemple switch
        {
            ExempleDemo.Correcte => Correcte,
            ExempleDemo.CalculFaux => "facture-06.pdf",
            ExempleDemo.Doublon => "facture-05.pdf",
            ExempleDemo.EcartMontant => "facture-07.pdf",
            ExempleDemo.BonInconnu => "facture-08.pdf",
            ExempleDemo.Scan => "facture-04.pdf",
            _ => throw new ArgumentOutOfRangeException(nameof(exemple))
        }, ct);

        if (exemple == ExempleDemo.Doublon && facture.Alertes.All(a => a.Type != TypeAlerte.Doublon))
        {
            // Un doublon a besoin d'un original : on l'ajoute si le visiteur ne l'a pas déjà déposé.
            await DeposerAsync(Correcte, ct);
            facture = await consulter.ObtenirAsync(facture.Id, ct);
        }
        return facture;
    }

    private Task<FactureDetailDto> DeposerAsync(string fichier, CancellationToken ct) =>
        deposer.ExecuterAsync(fichier, exemples.LireFacture(fichier), ct);
}
