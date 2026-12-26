using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;

namespace Factures.Application.CasUsage;

public sealed class ValiderFacture(
    IFactureRepository factures, ControleurFactures controleur, IUnitOfWork unitOfWork, TimeProvider horloge)
{
    public async Task<FactureDetailDto> ExecuterAsync(Guid id, uint version, string? motif, CancellationToken ct)
    {
        var facture = await factures.ExigerAsync(id, version, ct);
        facture.Valider(await controleur.PreparerContexteAsync(facture, ct), motif, horloge.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        return FactureDetailDto.Depuis(facture);
    }
}
