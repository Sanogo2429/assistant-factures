using Factures.Domain;

namespace Factures.Application.Interfaces;

public interface IBonCommandeRepository
{
    Task<BonCommande?> ObtenirParCleAsync(string cleNumero, CancellationToken ct);

    Task<IReadOnlyList<BonCommande>> ListerParClesAsync(IReadOnlyCollection<string> clesNumero, CancellationToken ct);

    Task<IReadOnlyList<BonCommande>> ListerAsync(CancellationToken ct);

    void Ajouter(BonCommande bon);
}
