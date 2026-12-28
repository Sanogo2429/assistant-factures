using System.Security.Cryptography;
using System.Text;
using Factures.Application.Interfaces;
using Factures.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;

namespace Factures.Infrastructure.Demo;

internal sealed class EspacesDemo(FacturesDbContext db, TimeProvider horloge) : IEspacesDemo
{
    public static readonly TimeSpan Duree = TimeSpan.FromHours(24);
    public const int DepotsMax = 20;

    /// <summary>Borne la taille de la base gratuite. Au-delà, les plus anciens laissent la place.</summary>
    public const int EspacesMax = 500;

    public (string Jeton, EspaceDemo Espace) Ajouter()
    {
        var jeton = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var espace = new EspaceEnregistre { Id = Empreinte(jeton), CreeLe = horloge.GetUtcNow() };
        db.Espaces.Add(espace);
        return (jeton, Ouvrir(espace.Id, espace.CreeLe));
    }

    public async Task<EspaceDemo?> TrouverAsync(string? jeton, CancellationToken ct)
    {
        if (jeton is not { Length: 64 })
        {
            return null;
        }
        var (id, limite) = (Empreinte(jeton), horloge.GetUtcNow() - Duree);
        var espace = await db.Espaces.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id && e.CreeLe > limite, ct);
        return espace is null ? null : Ouvrir(espace.Id, espace.CreeLe);
    }

    // Les méthodes suivantes agissent tout de suite en base, sans SaveChanges : une seule instruction SQL
    // vérifie et modifie, donc deux requêtes simultanées ne peuvent pas dépasser la limite.

    public async Task<bool> ReserverDepotAsync(Guid id, CancellationToken ct) =>
        await db.Espaces.Where(e => e.Id == id && e.Depots < DepotsMax)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Depots, e => e.Depots + 1), ct) == 1;

    public async Task SupprimerAsync(Guid id, CancellationToken ct)
    {
        await db.Espaces.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        await SupprimerContenusSansEspaceAsync(ct);
    }

    public async Task PurgerAsync(CancellationToken ct)
    {
        var limite = horloge.GetUtcNow() - Duree;
        await db.Espaces.Where(e => e.CreeLe <= limite).ExecuteDeleteAsync(ct);
        var enTrop = await db.Espaces.OrderByDescending(e => e.CreeLe).Skip(EspacesMax - 1).Select(e => e.Id).ToListAsync(ct);
        if (enTrop.Count > 0)
        {
            await db.Espaces.Where(e => enTrop.Contains(e.Id)).ExecuteDeleteAsync(ct);
        }
        await SupprimerContenusSansEspaceAsync(ct);
    }

    /// <summary>
    /// Couvre aussi une facture enregistrée juste après la suppression de son espace.
    /// Les données hors démo, dans l'espace commun, ne sont jamais touchées.
    /// </summary>
    private async Task SupprimerContenusSansEspaceAsync(CancellationToken ct)
    {
        await SansEspace(db.Factures).ExecuteDeleteAsync(ct);
        await SansEspace(db.BonsCommande).ExecuteDeleteAsync(ct);
    }

    private IQueryable<T> SansEspace<T>(IQueryable<T> lignes) where T : class =>
        lignes.IgnoreQueryFilters().Where(l =>
            EF.Property<Guid>(l, FacturesDbContext.EspaceId) != EspaceCourant.Commun
            && !db.Espaces.Any(e => e.Id == EF.Property<Guid>(l, FacturesDbContext.EspaceId)));

    private static EspaceDemo Ouvrir(Guid id, DateTimeOffset creeLe) => new(id, creeLe + Duree);

    private static Guid Empreinte(string jeton) => new(SHA256.HashData(Encoding.ASCII.GetBytes(jeton)).AsSpan(0, 16));
}
