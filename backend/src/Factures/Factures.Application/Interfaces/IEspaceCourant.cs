namespace Factures.Application.Interfaces;

/// <summary>
/// Espace dont les données sont lues et écrites pendant la requête. Hors démo, il n'y en a qu'un, commun à tous.
/// En démo, chaque visiteur a le sien.
/// </summary>
public interface IEspaceCourant
{
    /// <exception cref="InvalidOperationException">En démo, si aucun espace n'a été choisi.</exception>
    Guid Id { get; }

    void Choisir(Guid id);
}
