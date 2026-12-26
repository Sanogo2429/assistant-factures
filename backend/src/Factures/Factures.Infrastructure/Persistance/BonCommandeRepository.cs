using Factures.Application.Interfaces;
using Factures.Domain;
using Microsoft.EntityFrameworkCore;

namespace Factures.Infrastructure.Persistance;

internal sealed class BonCommandeRepository(FacturesDbContext db) : IBonCommandeRepository
{
    public Task<BonCommande?> ObtenirParCleAsync(string cleNumero, CancellationToken ct) =>
        db.BonsCommande.SingleOrDefaultAsync(b => b.CleNumero == cleNumero, ct);

    public async Task<IReadOnlyList<BonCommande>> ListerParClesAsync(
        IReadOnlyCollection<string> clesNumero, CancellationToken ct)
    {
        string[] cles = [.. clesNumero];
        return await db.BonsCommande.Where(b => cles.Contains(b.CleNumero)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<BonCommande>> ListerAsync(CancellationToken ct) =>
        await db.BonsCommande.OrderBy(b => b.CleNumero).ToListAsync(ct);

    public void Ajouter(BonCommande bon) => db.BonsCommande.Add(bon);
}
