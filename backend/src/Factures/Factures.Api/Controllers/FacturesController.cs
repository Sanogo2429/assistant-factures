using Factures.Application.CasUsage;
using Factures.Application.Dtos;
using Factures.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Controllers;

[ApiController]
[Route("api/factures")]
public sealed class FacturesController : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<FactureResumeDto>> Lister(
        [FromServices] ConsulterFactures consulter, StatutFacture? statut, CancellationToken ct) =>
        consulter.ListerAsync(statut, ct);

    [HttpGet("{id:guid}")]
    public Task<FactureDetailDto> Obtenir(
        [FromServices] ConsulterFactures consulter, Guid id, CancellationToken ct) =>
        consulter.ObtenirAsync(id, ct);

    [HttpGet("{id:guid}/document")]
    public async Task<FileContentResult> ObtenirDocument(
        [FromServices] ConsulterFactures consulter, Guid id, CancellationToken ct)
    {
        var fichier = await consulter.ObtenirDocumentAsync(id, ct);
        return File(fichier.Contenu, fichier.TypeContenu);
    }

    [HttpPost]
    public async Task<ActionResult<FactureDetailDto>> Deposer(
        [FromServices] DeposerFacture deposer, IFormFile fichier, CancellationToken ct)
    {
        var facture = await deposer.ExecuterAsync(fichier.FileName, await fichier.LireAsync(ct), ct);
        return CreatedAtAction(nameof(Obtenir), new { id = facture.Id }, facture);
    }

    [HttpPut("{id:guid}")]
    public Task<FactureDetailDto> Corriger(
        [FromServices] CorrigerFacture corriger, Guid id, CorrectionRequete requete, CancellationToken ct) =>
        corriger.ExecuterAsync(id, requete.Version, requete.Donnees, ct);

    [HttpPost("{id:guid}/validation")]
    public Task<FactureDetailDto> Valider(
        [FromServices] ValiderFacture valider, Guid id, DecisionRequete requete, CancellationToken ct) =>
        valider.ExecuterAsync(id, requete.Version, requete.Motif, ct);

    [HttpPost("{id:guid}/rejet")]
    public Task<FactureDetailDto> Rejeter(
        [FromServices] RejeterFacture rejeter, Guid id, DecisionRequete requete, CancellationToken ct) =>
        rejeter.ExecuterAsync(id, requete.Version, requete.Motif, ct);

    [HttpGet("export")]
    public async Task<FileContentResult> Exporter([FromServices] ExporterFactures exporter, CancellationToken ct)
    {
        var fichier = await exporter.ExecuterAsync(ct);
        return File(fichier.Contenu, fichier.TypeContenu, fichier.Nom);
    }
}
