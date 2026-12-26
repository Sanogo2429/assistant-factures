using Microsoft.AspNetCore.Mvc;

namespace Factures.Api.Erreurs;

/// <summary>Annonce dans Swagger une erreur au format ProblemDetails.</summary>
public sealed class ProblemeAttribute(int statut)
    : ProducesResponseTypeAttribute(typeof(ProblemDetails), statut, "application/problem+json");
