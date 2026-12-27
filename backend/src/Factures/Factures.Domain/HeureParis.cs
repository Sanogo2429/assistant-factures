using System.Globalization;

namespace Factures.Domain;

/// <summary>
/// Les instants sont enregistrés en UTC, mais toujours montrés à l'heure de Paris, été comme hiver,
/// quel que soit le réglage du serveur.
/// </summary>
public static class HeureParis
{
    private static readonly TimeZoneInfo Fuseau = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    public static DateTimeOffset Convertir(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Fuseau);

    /// <summary>« 27/12/2026 00:53 »</summary>
    public static string Afficher(DateTimeOffset instant) =>
        Convertir(instant).ToString("dd'/'MM'/'yyyy HH':'mm", CultureInfo.InvariantCulture);
}
