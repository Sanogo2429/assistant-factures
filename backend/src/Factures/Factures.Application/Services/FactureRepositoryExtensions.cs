using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Application.Services;

internal static class FactureRepositoryExtensions
{
    public static async Task<Facture> ExigerAsync(this IFactureRepository factures, Guid id, CancellationToken ct) =>
        await factures.ObtenirAsync(id, ct) ?? throw new IntrouvableException("Cette facture n'existe pas.");
}
