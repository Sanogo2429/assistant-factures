namespace Factures.Domain;

/// <summary>Données lues sur la facture. Un champ illisible reste null : on n'invente rien.</summary>
public sealed record DonneesFacture
{
    private readonly string? _fournisseur;
    private readonly string? _numero;
    private readonly string? _numeroBonCommande;

    public string? Fournisseur { get => _fournisseur; init => _fournisseur = Nettoyer(value); }
    public string? Numero { get => _numero; init => _numero = Nettoyer(value); }
    public DateOnly? Date { get; init; }
    public string? NumeroBonCommande { get => _numeroBonCommande; init => _numeroBonCommande = Nettoyer(value); }
    public decimal? MontantHt { get; init; }
    public decimal? MontantTva { get; init; }
    public decimal? MontantTtc { get; init; }

    private static string? Nettoyer(string? texte) => string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();
}
