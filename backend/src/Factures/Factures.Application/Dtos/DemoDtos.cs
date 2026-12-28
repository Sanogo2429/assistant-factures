namespace Factures.Application.Dtos;

public enum ExempleDemo
{
    Correcte,
    CalculFaux,
    Doublon,
    EcartMontant,
    BonInconnu,
    Scan
}

/// <param name="Jeton">Secret du visiteur, à ranger dans son cookie et nulle part ailleurs.</param>
public sealed record AccesDemoDto(string Jeton, DateTimeOffset ExpireLe);
