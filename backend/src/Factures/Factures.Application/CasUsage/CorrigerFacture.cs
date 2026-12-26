using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;

namespace Factures.Application.CasUsage;

public sealed class CorrigerFacture(
    IFactureRepository factures, ControleurFactures controleur, IUnitOfWork unitOfWork)
{
    public async Task<FactureDetailDto> ExecuterAsync(Guid id, DonneesFactureDto donnees, CancellationToken ct)
    {
        var facture = await factures.ExigerAsync(id, ct);
        var anciennesSemblables = await controleur.ListerSemblablesAsync(facture, ct);

        facture.Corriger(donnees.VersDomaine());
        await controleur.ActualiserAsync(facture, anciennesSemblables, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return FactureDetailDto.Depuis(facture);
    }
}
