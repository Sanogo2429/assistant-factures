namespace Factures.Application.Interfaces;

/// <summary>Conserve les fichiers déposés, hors de la base.</summary>
public interface IStockageDocuments
{
    /// <summary>Enregistre le fichier et renvoie la clé qui permet de le retrouver.</summary>
    Task<string> EnregistrerAsync(byte[] contenu, CancellationToken ct);

    /// <summary>Renvoie null si le fichier n'existe plus.</summary>
    Task<byte[]?> LireAsync(string cle, CancellationToken ct);

    Task SupprimerAsync(string cle, CancellationToken ct);
}
