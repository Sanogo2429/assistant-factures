using Factures.Application.Interfaces;

namespace Factures.Infrastructure.Persistance;

/// <param name="obligatoire">En démo : un oubli provoque une erreur, plutôt que de montrer un espace commun.</param>
internal sealed class EspaceCourant(bool obligatoire) : IEspaceCourant
{
    /// <summary>Espace unique, hors démo.</summary>
    public static readonly Guid Commun = Guid.Empty;

    private Guid? _id;

    public Guid Id => _id ?? (obligatoire
        ? throw new InvalidOperationException("Aucun espace de démo n'a été choisi pour cette requête.")
        : Commun);

    public void Choisir(Guid id) => _id = id;
}
