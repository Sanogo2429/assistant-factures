using Factures.Application.Dtos;
using Factures.Application.Interfaces;

namespace Factures.Application.CasUsage;

public sealed class ConsulterBonsCommande(IBonCommandeRepository bons)
{
    public async Task<IReadOnlyList<BonCommandeDto>> ListerAsync(CancellationToken ct) =>
        [.. (await bons.ListerAsync(ct)).Select(BonCommandeDto.Depuis)];
}
