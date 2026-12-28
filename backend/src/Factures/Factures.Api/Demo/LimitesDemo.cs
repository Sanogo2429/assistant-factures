using System.Net;
using System.Threading.RateLimiting;

namespace Factures.Api.Demo;

/// <summary>Protège l'hébergement gratuit. Les compteurs sont en mémoire : ils repartent de zéro au redémarrage.</summary>
public sealed class LimitesDemo : IDisposable
{
    public const int RequetesParVisiteur = 120;
    /// <summary>Plus large : plusieurs visiteurs peuvent partager une adresse, dans une entreprise par exemple.</summary>
    public const int RequetesParAdresse = 300;
    public const int EspacesParAdresse = 20;

    private readonly PartitionedRateLimiter<string> _visiteurs = Creer(RequetesParVisiteur, TimeSpan.FromMinutes(1));
    private readonly PartitionedRateLimiter<string> _adresses = Creer(RequetesParAdresse, TimeSpan.FromMinutes(1));
    private readonly PartitionedRateLimiter<string> _creations = Creer(EspacesParAdresse, TimeSpan.FromHours(1));

    public bool AutoriserVisiteur(Guid espace) => _visiteurs.AttemptAcquire(espace.ToString()).IsAcquired;
    public bool AutoriserAdresse(HttpContext http) => _adresses.AttemptAcquire(Adresse(http)).IsAcquired;
    public bool AutoriserCreation(HttpContext http) => _creations.AttemptAcquire(Adresse(http)).IsAcquired;

    /// <summary>
    /// Adresse annoncée par Vercel. Un robot qui appelle Render directement peut l'inventer : le nombre total
    /// d'espaces est donc limité aussi, en base.
    /// </summary>
    private static string Adresse(HttpContext http) =>
        IPAddress.TryParse(http.Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim(), out var ip)
            ? ip.ToString()
            : http.Connection.RemoteIpAddress?.ToString() ?? "";

    private static PartitionedRateLimiter<string> Creer(int maximum, TimeSpan periode) =>
        PartitionedRateLimiter.Create<string, string>(cle => RateLimitPartition.GetFixedWindowLimiter(cle,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = maximum, Window = periode }));

    public void Dispose()
    {
        _visiteurs.Dispose();
        _adresses.Dispose();
        _creations.Dispose();
    }
}
