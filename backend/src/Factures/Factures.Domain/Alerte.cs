namespace Factures.Domain;

public enum TypeAlerte
{
    ChampManquant,
    TotalIncoherent,
    Doublon,
    BonAbsent,
    BonInconnu,
    MauvaisFournisseur,
    EcartMontant,
    FichierDejaDepose
}

public enum ChampFacture
{
    Fournisseur,
    Numero,
    Date,
    BonCommande,
    MontantHt,
    MontantTva,
    MontantTtc
}

/// <summary>Anomalie signalée à l'utilisateur. <paramref name="Champ"/> indique le champ à mettre en évidence, ou null si
/// l'alerte porte sur le fichier entier.</summary>
public sealed record Alerte(TypeAlerte Type, ChampFacture? Champ, string Message);
