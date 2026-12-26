using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Application.Services;

internal static class FactureRepositoryExtensions
{
    public static async Task<Facture> ExigerAsync(this IFactureRepository factures, Guid id, CancellationToken ct) =>
        await factures.ObtenirAsync(id, ct) ?? throw new IntrouvableException("Cette facture n'existe pas.");

    /// <summary>
    /// Exige que la facture n'ait pas changé depuis que l'utilisateur l'a affichée (<paramref name="versionVue"/>).
    /// Sans cela, il écraserait sans le savoir le travail d'un autre.
    /// </summary>
    public static async Task<Facture> ExigerAsync(
        this IFactureRepository factures, Guid id, uint versionVue, CancellationToken ct)
    {
        var facture = await factures.ExigerAsync(id, ct);
        return facture.Version == versionVue ? facture : throw new ConflitException();
    }
}
