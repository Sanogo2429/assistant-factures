using Factures.Domain;

namespace Factures.Application.Interfaces;

/// <summary>Fichiers fictifs livrés avec la démo.</summary>
public interface IExemplesDemo
{
    byte[] BonsCommande { get; }

    byte[] LireFacture(string nomFichier);

    /// <summary>Ce qui est écrit sur la facture, connu d'avance car elle est fabriquée.</summary>
    DonneesFacture DonneesConnues(string nomFichier);
}
