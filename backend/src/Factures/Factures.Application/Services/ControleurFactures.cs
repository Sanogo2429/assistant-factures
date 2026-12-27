using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Application.Services;

/// <summary>
/// Rassemble ce dont le domaine a besoin pour contrôler une facture : son bon et les factures semblables.
/// </summary>
public sealed class ControleurFactures(IFactureRepository factures, IBonCommandeRepository bons)
{
    /// <summary>
    /// Contrôle la facture modifiée, et celles dont une alerte de doublon ou de fichier dépend d'elle.
    /// </summary>
    /// <param name="anciennes">Factures qui lui ressemblaient avant la modification (voir <see cref="ListerSemblablesAsync"/>).</param>
    public async Task ActualiserAsync(Facture modifiee, IReadOnlyList<Facture> anciennes, CancellationToken ct)
    {
        var semblables = await ListerSemblablesAsync(modifiee, ct);
        List<Facture> aControler = [.. semblables.Concat(anciennes).Append(modifiee).DistinctBy(f => f.Id)];

        foreach (var facture in aControler.Where(f => f.Statut == StatutFacture.AVerifier))
        {
            // La facture modifiée est ajoutée à la main : la base ne connaît pas encore ses changements.
            // Les autres sont relues pour chacune : une semblable par le fichier peut avoir un tout autre doublon.
            var autres = (await ListerSemblablesAsync(facture, ct)).Append(modifiee);
            facture.Controler(Contexte(facture, await TrouverBonAsync(facture, ct), autres));
        }
    }

    public async Task<ContexteControle> PreparerContexteAsync(Facture facture, CancellationToken ct) =>
        await PreparerContexteAsync(facture, await TrouverBonAsync(facture, ct), ct);

    /// <summary>Avec un bon déjà connu, par exemple en cours d'import et pas encore enregistré.</summary>
    public async Task<ContexteControle> PreparerContexteAsync(Facture facture, BonCommande? bon, CancellationToken ct) =>
        Contexte(facture, bon, await ListerSemblablesAsync(facture, ct));

    /// <summary>Factures ayant le même fournisseur et le même numéro, ou venant du même fichier.</summary>
    public async Task<IReadOnlyList<Facture>> ListerSemblablesAsync(Facture facture, CancellationToken ct)
    {
        IReadOnlyList<Facture> parCles = facture is { CleFournisseur: { } fournisseur, CleNumero: { } numero }
            ? await factures.ListerParClesAsync(fournisseur, numero, ct)
            : [];
        IReadOnlyList<Facture> parFichier = facture.EmpreinteFichier is { } empreinte
            ? await factures.ListerParEmpreinteAsync(empreinte, ct)
            : [];
        return [.. parCles.Concat(parFichier).DistinctBy(f => f.Id)];
    }

    private static ContexteControle Contexte(Facture facture, BonCommande? bon, IEnumerable<Facture> autres)
    {
        var liste = autres.ToList();
        return new(bon, liste.Any(facture.EstDoublonDe), facture.TrouverMemeFichier(liste));
    }

    private async Task<BonCommande?> TrouverBonAsync(Facture facture, CancellationToken ct) =>
        CleComparaison.Numero(facture.Donnees.NumeroBonCommande) is { } cle
            ? await bons.ObtenirParCleAsync(cle, ct)
            : null;
}
