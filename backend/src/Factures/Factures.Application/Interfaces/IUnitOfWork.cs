namespace Factures.Application.Interfaces;

/// <summary>Seul endroit qui enregistre en base : tout est enregistré, ou rien.</summary>
public interface IUnitOfWork
{
    /// <exception cref="ConflitException">Quelqu'un d'autre a modifié les mêmes données entre-temps.</exception>
    Task SaveChangesAsync(CancellationToken ct);
}
