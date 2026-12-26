using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;

namespace Factures.Application.CasUsage;

public sealed class RejeterFacture(
    IFactureRepository factures, ControleurFactures controleur, IUnitOfWork unitOfWork, TimeProvider horloge)
{
    public async Task<FactureDetailDto> ExecuterAsync(Guid id, uint version, string? motif, CancellationToken ct)
    {
        var facture = await factures.ExigerAsync(id, version, ct);
        facture.Rejeter(motif, horloge.GetUtcNow());
        // Une facture rejetée ne compte plus comme doublon : ses semblables perdent peut-être leur alerte.
        await controleur.ActualiserAsync(facture, [], ct);
        await unitOfWork.SaveChangesAsync(ct);
        return FactureDetailDto.Depuis(facture);
    }
}
