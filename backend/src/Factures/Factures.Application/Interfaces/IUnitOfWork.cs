namespace Factures.Application.Interfaces;

/// <summary>Seul endroit qui enregistre en base : tout est enregistré, ou rien.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
