using Factures.Application.Dtos;
using Factures.Application.Interfaces;

namespace Factures.Application.CasUsage;

/// <summary>En démo, remplace le dépôt de fichier : le visiteur choisit une facture fictive.</summary>
public sealed class DeposerExemple(
    IEspacesDemo espaces,
    IEspaceCourant courant,
    IExemplesDemo exemples,
    DeposerFacture deposer)
{
    public async Task<FactureDetailDto> ExecuterAsync(ExempleDemo exemple, CancellationToken ct)
    {
        if (!await espaces.ReserverDepotAsync(courant.Id, ct))
        {
            throw new LimiteDemoException(
                "Vous avez déposé le maximum de factures pour cette démo. Cliquez sur « Recommencer la démo ».");
        }

        if (exemple == ExempleDemo.Doublon)
        {
            // Un doublon a besoin d'un original : les deux exemplaires sont déposés.
            await DeposerAsync("facture-01.pdf", ct);
        }
        return await DeposerAsync(exemple switch
        {
            ExempleDemo.Correcte => "facture-02.pdf",
            ExempleDemo.CalculFaux => "facture-06.pdf",
            ExempleDemo.Doublon => "facture-05.pdf",
            ExempleDemo.EcartMontant => "facture-07.pdf",
            ExempleDemo.BonInconnu => "facture-08.pdf",
            ExempleDemo.Scan => "facture-04.pdf",
            _ => throw new ArgumentOutOfRangeException(nameof(exemple))
        }, ct);
    }

    private Task<FactureDetailDto> DeposerAsync(string fichier, CancellationToken ct) =>
        deposer.ExecuterAsync(fichier, exemples.LireFacture(fichier), ct);
}
