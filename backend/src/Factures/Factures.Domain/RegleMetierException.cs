namespace Factures.Domain;

/// <summary>Action refusée par une règle métier. Le message est destiné à l'utilisateur.</summary>
public sealed class RegleMetierException(string message) : Exception(message);
