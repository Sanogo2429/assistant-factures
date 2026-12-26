using Factures.Domain;

namespace Factures.Application.Interfaces;

public interface ILectureClient
{
    /// <summary>Lit un document. Les champs illisibles sont null.</summary>
    /// <exception cref="LectureIndisponibleException">Le service de lecture ne répond pas.</exception>
    Task<DonneesFacture> LireAsync(byte[] contenu, string typeContenu, CancellationToken ct);
}
