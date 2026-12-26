using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Domain;

namespace Factures.Application.CasUsage;

/// <summary>Lectures simples : la liste, le détail et le document d'origine.</summary>
public sealed class ConsulterFactures(IFactureRepository factures, IStockageDocuments stockage)
{
    public async Task<IReadOnlyList<FactureResumeDto>> ListerAsync(StatutFacture? statut, CancellationToken ct) =>
        [.. (await factures.ListerAsync(statut, ct)).Select(FactureResumeDto.Depuis)];

    public async Task<FactureDetailDto> ObtenirAsync(Guid id, CancellationToken ct) =>
        FactureDetailDto.Depuis(await factures.ExigerAsync(id, ct));

    public async Task<FichierDto> ObtenirDocumentAsync(Guid id, CancellationToken ct)
    {
        var document = (await factures.ExigerAsync(id, ct)).Document;
        var contenu = await stockage.LireAsync(document.CleStockage, ct)
            ?? throw new IntrouvableException("Le document de cette facture est introuvable.");
        return new FichierDto(document.NomFichier, document.TypeContenu, contenu);
    }
}
