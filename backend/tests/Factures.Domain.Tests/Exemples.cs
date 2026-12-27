using Factures.Domain;

namespace Factures.Domain.Tests;

/// <summary>Une facture et un bon parfaitement cohérents, que chaque test abîme à sa façon.</summary>
internal static class Exemples
{
    public static readonly DateTimeOffset Maintenant = new(2026, 3, 10, 9, 30, 0, TimeSpan.Zero);

    public static readonly DonneesFacture Donnees = new()
    {
        Fournisseur = "Dupont SARL",
        Numero = "FA-2026-001",
        Date = new DateOnly(2026, 3, 1),
        NumeroBonCommande = "BC-100",
        MontantHt = 100.00m,
        MontantTva = 20.00m,
        MontantTtc = 120.00m
    };

    public static BonCommande Bon(string fournisseur = "Dupont SARL", decimal montantHt = 100.00m) =>
        new("BC-100", fournisseur, montantHt);

    public static ContexteControle SansAnomalie => new(Bon(), EstDoublon: false);

    public static Facture Facture(
        DonneesFacture? donnees = null, string empreinte = "abc", DateTimeOffset? deposeeLe = null) =>
        new(donnees ?? Donnees, new DocumentOrigine("facture.pdf", "application/pdf", "cle"), empreinte, deposeeLe ?? Maintenant);

    public static TheoryData<ChampFacture> ChampsObligatoires =>
    [
        ChampFacture.Fournisseur, ChampFacture.Numero, ChampFacture.Date,
        ChampFacture.MontantHt, ChampFacture.MontantTva, ChampFacture.MontantTtc
    ];

    public static DonneesFacture DonneesSans(ChampFacture champ) => champ switch
    {
        ChampFacture.Fournisseur => Donnees with { Fournisseur = null },
        ChampFacture.Numero => Donnees with { Numero = null },
        ChampFacture.Date => Donnees with { Date = null },
        ChampFacture.BonCommande => Donnees with { NumeroBonCommande = null },
        ChampFacture.MontantHt => Donnees with { MontantHt = null },
        ChampFacture.MontantTva => Donnees with { MontantTva = null },
        ChampFacture.MontantTtc => Donnees with { MontantTtc = null },
        _ => throw new ArgumentOutOfRangeException(nameof(champ))
    };
}
