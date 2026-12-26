using Factures.Application.Interfaces;

namespace Factures.Infrastructure.Stockage;

/// <summary>
/// Range les documents dans un dossier, sous un nom tiré au hasard.
/// Le nom donné par l'utilisateur ne sert jamais de chemin.
/// </summary>
public sealed class StockageDisque(string dossier) : IStockageDocuments
{
    public async Task<string> EnregistrerAsync(byte[] contenu, CancellationToken ct)
    {
        Directory.CreateDirectory(dossier);
        var cle = Guid.NewGuid().ToString("N");
        try
        {
            await File.WriteAllBytesAsync(Chemin(cle), contenu, ct);
        }
        catch
        {
            // Disque plein ou annulation : on ne laisse pas un fichier à moitié écrit.
            File.Delete(Chemin(cle));
            throw;
        }
        return cle;
    }

    public async Task<byte[]?> LireAsync(string cle, CancellationToken ct) =>
        File.Exists(Chemin(cle)) ? await File.ReadAllBytesAsync(Chemin(cle), ct) : null;

    public Task SupprimerAsync(string cle, CancellationToken ct)
    {
        if (File.Exists(Chemin(cle)))
        {
            File.Delete(Chemin(cle));
        }
        return Task.CompletedTask;
    }

    private string Chemin(string cle) =>
        Guid.TryParseExact(cle, "N", out _)
            ? Path.Combine(dossier, cle)
            : throw new ArgumentException("Clé de document invalide.", nameof(cle));
}
