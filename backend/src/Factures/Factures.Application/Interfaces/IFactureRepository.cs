using Factures.Domain;

namespace Factures.Application.Interfaces;

public interface IFactureRepository
{
    Task<Facture?> ObtenirAsync(Guid id, CancellationToken ct);

    /// <summary>Factures enregistrées, de la plus récente à la plus ancienne. Sans statut : toutes.</summary>
    Task<IReadOnlyList<Facture>> ListerAsync(StatutFacture? statut, CancellationToken ct);

    /// <summary>Factures enregistrées ayant ces deux clés, quel que soit leur statut.</summary>
    Task<IReadOnlyList<Facture>> ListerParClesAsync(string cleFournisseur, string cleNumero, CancellationToken ct);

    void Ajouter(Facture facture);
}
