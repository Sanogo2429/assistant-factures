namespace Factures.Domain;

public sealed class BonCommande
{
    public BonCommande(string numero, string fournisseur, decimal montantHt)
    {
        CleNumero = CleComparaison.Numero(numero)
            ?? throw new RegleMetierException("Le numéro du bon de commande est obligatoire.");
        if (CleComparaison.Fournisseur(fournisseur) is null)
        {
            throw new RegleMetierException("Le fournisseur du bon de commande est obligatoire.");
        }
        if (montantHt < 0)
        {
            throw new RegleMetierException("Le montant du bon de commande ne peut pas être négatif.");
        }

        Id = Guid.CreateVersion7();
        Numero = numero.Trim();
        Fournisseur = fournisseur.Trim();
        MontantHt = montantHt;
    }

    public Guid Id { get; private set; }
    public string Numero { get; private set; }
    public string CleNumero { get; private set; }
    public string Fournisseur { get; private set; }
    public decimal MontantHt { get; private set; }
}
