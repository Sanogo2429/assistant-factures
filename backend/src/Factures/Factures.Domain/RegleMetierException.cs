namespace Factures.Domain;

/// <summary>Action refusée par une règle métier. Le message est destiné à l'utilisateur.</summary>
public class RegleMetierException(string message) : Exception(message);

/// <summary>La facture est validée ou rejetée : la décision est définitive.</summary>
public sealed class FactureDejaTraiteeException()
    : RegleMetierException("Cette facture a déjà été traitée : elle ne peut plus être modifiée.");
