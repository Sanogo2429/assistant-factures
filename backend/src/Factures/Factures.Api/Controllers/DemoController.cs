using System.Text.Json.Serialization;
using Factures.Api.Demo;
using Factures.Application.CasUsage;
using Factures.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Controllers;

public sealed record EtatDemo(DateTimeOffset ExpireLe);

public sealed record ExempleRequete([property: JsonRequired] ExempleDemo Exemple);

[ApiController]
[Route("api/demo")]
[DemoSeulement]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class DemoController : ControllerBase
{
    [HttpPost("espace")]
    public async Task<EtatDemo> Ouvrir([FromServices] OuvrirDemo ouvrir, CancellationToken ct) =>
        Repondre(await ouvrir.OuvrirAsync(Request.LireJetonDemo(), ct));

    [HttpPost("recommencer")]
    public async Task<EtatDemo> Recommencer([FromServices] OuvrirDemo ouvrir, CancellationToken ct) =>
        Repondre(await ouvrir.RecommencerAsync(Request.LireJetonDemo(), ct));

    [HttpPost("factures")]
    public async Task<ActionResult<FactureDetailDto>> Deposer(
        [FromServices] DeposerExemple deposer, ExempleRequete requete, CancellationToken ct)
    {
        var facture = await deposer.ExecuterAsync(requete.Exemple, ct);
        return CreatedAtAction(nameof(FacturesController.Obtenir), "Factures", new { id = facture.Id }, facture);
    }

    private EtatDemo Repondre(AccesDemoDto acces)
    {
        Response.PoserJetonDemo(acces);
        return new(acces.ExpireLe);
    }
}
