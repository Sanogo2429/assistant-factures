using Factures.Domain;

namespace Factures.Application.Dtos;

public sealed record BonCommandeDto(string Numero, string Fournisseur, decimal MontantHt)
{
    public static BonCommandeDto Depuis(BonCommande bon) => new(bon.Numero, bon.Fournisseur, bon.MontantHt);
}

public sealed record ResultatImportDto(int Ajoutes, int MisAJour);
