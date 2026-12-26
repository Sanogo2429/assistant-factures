namespace GenerateurFactures;

internal sealed record Fournisseur(string Nom, string Adresse, string Ville, string Siret, decimal TauxTva);

/// <summary>Une fausse facture, telle qu'elle est imprimée : ses erreurs volontaires comprises.</summary>
internal sealed record Facture(
    string Fichier,
    char Modele,
    Fournisseur Fournisseur,
    string Numero,
    DateOnly Date,
    string? Bon,
    decimal Ht,
    decimal Tva,
    decimal Ttc,
    string[] AlertesAttendues,
    bool Scan)
{
    /// <summary>Deux lignes d'articles dont la somme fait exactement le HT.</summary>
    public (string Libelle, int Quantite, decimal Total)[] Articles
    {
        get
        {
            var premier = decimal.Round(Ht * 0.6m, 2);
            return [("Prestation principale", 1, premier), ("Fournitures et frais", 2, Ht - premier)];
        }
    }
}
