using Factures.Application;
using Factures.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Factures.Infrastructure.Persistance;

internal sealed class UnitOfWork(FacturesDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException e)
        {
            throw new ConflitException(e);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Deux imports simultanés ont créé le même bon de commande.
            throw new ConflitException(e);
        }
    }
}
