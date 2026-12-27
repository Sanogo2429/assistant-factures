using Factures.Domain;

namespace Factures.Application.Dtos;

public sealed record DonneesFactureDto(
    string? Fournisseur,
    string? Numero,
    DateOnly? Date,
    string? NumeroBonCommande,
    decimal? MontantHt,
    decimal? MontantTva,
    decimal? MontantTtc)
{
    public static DonneesFactureDto Depuis(DonneesFacture d) =>
        new(d.Fournisseur, d.Numero, d.Date, d.NumeroBonCommande, d.MontantHt, d.MontantTva, d.MontantTtc);

    public DonneesFacture VersDomaine() => new()
    {
        Fournisseur = Fournisseur,
        Numero = Numero,
        Date = Date,
        NumeroBonCommande = NumeroBonCommande,
        MontantHt = MontantHt,
        MontantTva = MontantTva,
        MontantTtc = MontantTtc
    };
}

public sealed record AlerteDto(TypeAlerte Type, ChampFacture? Champ, string Message)
{
    public static IReadOnlyList<AlerteDto> Depuis(Facture facture) =>
        [.. facture.Alertes.Select(a => new AlerteDto(a.Type, a.Champ, a.Message))];
}

/// <summary>Une ligne de la liste des factures.</summary>
public sealed record FactureResumeDto(
    Guid Id,
    string? Fournisseur,
    string? Numero,
    DateOnly? Date,
    decimal? MontantTtc,
    StatutFacture Statut,
    DateTimeOffset DeposeeLe,
    IReadOnlyList<AlerteDto> Alertes)
{
    public static FactureResumeDto Depuis(Facture f) =>
        new(f.Id, f.Donnees.Fournisseur, f.Donnees.Numero, f.Donnees.Date, f.Donnees.MontantTtc,
            f.Statut, f.DeposeeLe, AlerteDto.Depuis(f));
}

/// <param name="Version">À renvoyer avec chaque modification, pour ne pas écraser celle d'un autre.</param>
public sealed record FactureDetailDto(
    Guid Id,
    uint Version,
    DonneesFactureDto Donnees,
    StatutFacture Statut,
    string? Motif,
    DateTimeOffset DeposeeLe,
    DateTimeOffset? DecideeLe,
    string NomFichier,
    string TypeContenu,
    IReadOnlyList<AlerteDto> Alertes)
{
    public static FactureDetailDto Depuis(Facture f) =>
        new(f.Id, f.Version, DonneesFactureDto.Depuis(f.Donnees), f.Statut, f.Motif, f.DeposeeLe, f.DecideeLe,
            f.Document.NomFichier, f.Document.TypeContenu, AlerteDto.Depuis(f));
}

public sealed record FichierDto(string Nom, string TypeContenu, byte[] Contenu);
