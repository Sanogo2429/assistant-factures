using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Application.Services;

/// <summary>
/// Rassemble ce dont le domaine a besoin pour contrôler une facture : son bon et les factures semblables.
/// </summary>
public sealed class ControleurFactures(IFactureRepository factures, IBonCommandeRepository bons)
{
    /// <summary>
    /// Contrôle la facture modifiée, et celles dont l'alerte de doublon dépend d'elle.
    /// </summary>
    /// <param name="anciennes">Factures qui lui ressemblaient avant la modification (voir <see cref="ListerSemblablesAsync"/>).</param>
    public async Task ActualiserAsync(Facture modifiee, IReadOnlyList<Facture> anciennes, CancellationToken ct)
    {
        // La facture modifiée est ajoutée à la main : la base ne connaît pas encore ses changements.
        var semblables = await ListerSemblablesAsync(modifiee, ct);
        List<Facture> groupe = [.. semblables.Concat(anciennes).Append(modifiee).DistinctBy(f => f.Id)];

        foreach (var facture in groupe.Where(f => f.Statut == StatutFacture.AVerifier))
        {
            // Une ancienne semblable peut avoir d'autres doublons, qui ont les mêmes clés : ils sont dans le groupe.
            facture.Controler(new ContexteControle(
                await TrouverBonAsync(facture, ct),
                groupe.Any(facture.EstDoublonDe)));
        }
    }

    public async Task<ContexteControle> PreparerContexteAsync(Facture facture, CancellationToken ct) =>
        new(await TrouverBonAsync(facture, ct), await EstDoublonAsync(facture, ct));

    public async Task<bool> EstDoublonAsync(Facture facture, CancellationToken ct) =>
        (await ListerSemblablesAsync(facture, ct)).Any(facture.EstDoublonDe);

    public async Task<IReadOnlyList<Facture>> ListerSemblablesAsync(Facture facture, CancellationToken ct) =>
        facture is { CleFournisseur: { } fournisseur, CleNumero: { } numero }
            ? await factures.ListerParClesAsync(fournisseur, numero, ct)
            : [];

    private async Task<BonCommande?> TrouverBonAsync(Facture facture, CancellationToken ct) =>
        CleComparaison.Numero(facture.Donnees.NumeroBonCommande) is { } cle
            ? await bons.ObtenirParCleAsync(cle, ct)
            : null;
}
