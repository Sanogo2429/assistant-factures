using System.Diagnostics.CodeAnalysis;

namespace Factures.Domain;

public sealed class BonCommande
{
    public BonCommande(string numero, string fournisseur, decimal montantHt)
    {
        CleNumero = CleComparaison.Numero(numero)
            ?? throw new RegleMetierException("Le numéro du bon de commande est obligatoire.");
        Id = Guid.CreateVersion7();
        Numero = Saisie.Texte(numero)!;
        Modifier(fournisseur, montantHt);
    }

    public Guid Id { get; private set; }
    public string Numero { get; private set; }
    public string CleNumero { get; private set; }
    public string Fournisseur { get; private set; }
    public decimal MontantHt { get; private set; }

    /// <summary>Met à jour le bon. Son numéro ne change jamais : c'est lui qui l'identifie.</summary>
    [MemberNotNull(nameof(Fournisseur))]
    public void Modifier(string fournisseur, decimal montantHt)
    {
        if (CleComparaison.Fournisseur(fournisseur) is null)
        {
            throw new RegleMetierException("Le fournisseur du bon de commande est obligatoire.");
        }
        if (montantHt < 0)
        {
            throw new RegleMetierException("Le montant du bon de commande ne peut pas être négatif.");
        }

        // Tout est vérifié avant de modifier quoi que ce soit.
        var (nom, montant) = (Saisie.Texte(fournisseur)!, Saisie.Montant(montantHt)!.Value);
        Fournisseur = nom;
        MontantHt = montant;
    }
}
