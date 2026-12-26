namespace Factures.Domain;

/// <summary>Référence du fichier déposé. Le fichier lui-même est stocké hors de la base.</summary>
public sealed record DocumentOrigine(string NomFichier, string TypeContenu, string CleStockage);
