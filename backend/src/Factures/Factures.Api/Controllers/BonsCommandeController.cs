using Factures.Application.CasUsage;
using Factures.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Controllers;

[ApiController]
[Route("api/bons-commande")]
public sealed class BonsCommandeController : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<BonCommandeDto>> Lister(
        [FromServices] ConsulterBonsCommande consulter, CancellationToken ct) =>
        consulter.ListerAsync(ct);

    [HttpPost("import")]
    public async Task<ResultatImportDto> Importer(
        [FromServices] ImporterBonsCommande importer, IFormFile fichier, CancellationToken ct) =>
        await importer.ExecuterAsync(await fichier.LireAsync(ct), ct);
}
