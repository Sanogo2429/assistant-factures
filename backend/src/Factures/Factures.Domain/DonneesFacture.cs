namespace Factures.Domain;

/// <summary>Données lues sur la facture. Un champ illisible reste null : on n'invente rien.</summary>
public sealed record DonneesFacture
{
    private readonly string? _fournisseur;
    private readonly string? _numero;
    private readonly string? _numeroBonCommande;
    private readonly decimal? _montantHt;
    private readonly decimal? _montantTva;
    private readonly decimal? _montantTtc;

    public string? Fournisseur { get => _fournisseur; init => _fournisseur = Saisie.Texte(value); }
    public string? Numero { get => _numero; init => _numero = Saisie.Texte(value); }
    public DateOnly? Date { get; init; }
    public string? NumeroBonCommande { get => _numeroBonCommande; init => _numeroBonCommande = Saisie.Texte(value); }
    public decimal? MontantHt { get => _montantHt; init => _montantHt = Saisie.Montant(value); }
    public decimal? MontantTva { get => _montantTva; init => _montantTva = Saisie.Montant(value); }
    public decimal? MontantTtc { get => _montantTtc; init => _montantTtc = Saisie.Montant(value); }
}
