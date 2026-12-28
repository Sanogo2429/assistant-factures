using Factures.Api.Demo;
using Factures.Api.Erreurs;
using Factures.Application.CasUsage;
using Factures.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Controllers;

[ApiController]
[Route("api/bons-commande")]
[Probleme(500)]
public sealed class BonsCommandeController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BonCommandeDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<BonCommandeDto>> Lister(
        [FromServices] ConsulterBonsCommande consulter, CancellationToken ct) =>
        consulter.ListerAsync(ct);

    [HttpPost("import")]
    [InterditEnDemo]
    [ProducesResponseType<ResultatImportDto>(StatusCodes.Status200OK)]
    [Probleme(400)]
    [Probleme(409)]
    public async Task<ResultatImportDto> Importer(
        [FromServices] ImporterBonsCommande importer, IFormFile fichier, CancellationToken ct) =>
        await importer.ExecuterAsync(await fichier.LireAsync(ct), ct);
}
