using Factures.Application.Interfaces;
using Factures.Domain;
using Microsoft.EntityFrameworkCore;

namespace Factures.Infrastructure.Persistance;

internal sealed class FactureRepository(FacturesDbContext db) : IFactureRepository
{
    public Task<Facture?> ObtenirAsync(Guid id, CancellationToken ct) =>
        db.Factures.SingleOrDefaultAsync(f => f.Id == id, ct);

    public async Task<IReadOnlyList<Facture>> ListerAsync(StatutFacture? statut, CancellationToken ct) =>
        await db.Factures
            .Where(f => statut == null || f.Statut == statut)
            .OrderByDescending(f => f.DeposeeLe).ThenByDescending(f => f.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Facture>> ListerParClesAsync(
        string cleFournisseur, string cleNumero, CancellationToken ct) =>
        await db.Factures
            .Where(f => f.CleFournisseur == cleFournisseur && f.CleNumero == cleNumero)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Facture>> ListerParEmpreinteAsync(string empreinteFichier, CancellationToken ct) =>
        await db.Factures.Where(f => f.EmpreinteFichier == empreinteFichier).ToListAsync(ct);

    public void Ajouter(Facture facture) => db.Factures.Add(facture);
}
