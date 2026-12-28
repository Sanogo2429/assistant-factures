namespace Factures.Application.Interfaces;

/// <summary>Fichiers fictifs livrés avec la démo.</summary>
public interface IExemplesDemo
{
    byte[] BonsCommande { get; }

    byte[] LireFacture(string nomFichier);
}
