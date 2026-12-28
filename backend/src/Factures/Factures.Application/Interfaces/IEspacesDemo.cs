namespace Factures.Application.Interfaces;

public sealed record EspaceDemo(Guid Id, DateTimeOffset ExpireLe);

/// <summary>Espaces temporaires des visiteurs de la démo.</summary>
public interface IEspacesDemo
{
    /// <summary>
    /// Prépare un espace, enregistré au prochain IUnitOfWork.SaveChangesAsync. Le jeton est le secret du visiteur :
    /// la base n'en garde que l'empreinte.
    /// </summary>
    (string Jeton, EspaceDemo Espace) Ajouter();

    /// <summary>Null si le jeton est inconnu ou l'espace expiré.</summary>
    Task<EspaceDemo?> TrouverAsync(string? jeton, CancellationToken ct);

    /// <summary>Compte un dépôt. Faux si le visiteur a atteint sa limite.</summary>
    Task<bool> ReserverDepotAsync(Guid id, CancellationToken ct);

    /// <summary>Supprime l'espace et tout son contenu, immédiatement.</summary>
    Task SupprimerAsync(Guid id, CancellationToken ct);

    /// <summary>Supprime les espaces expirés, et les plus anciens s'il y en a trop.</summary>
    Task PurgerAsync(CancellationToken ct);
}
