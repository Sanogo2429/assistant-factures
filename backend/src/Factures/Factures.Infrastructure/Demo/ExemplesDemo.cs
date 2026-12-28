using System.Text.Json;
using Factures.Application.Interfaces;
using Factures.Domain;

namespace Factures.Infrastructure.Demo;

/// <summary>
/// Les fichiers d'exemple, gardés en mémoire. Ils servent aussi de stockage : l'hébergeur gratuit n'a pas de disque
/// durable, et la démo n'accepte aucun autre document.
/// </summary>
internal sealed class ExemplesDemo(string dossier) : IExemplesDemo, IStockageDocuments
{
    private readonly Dictionary<string, byte[]> _factures = Directory
        .GetFiles(Path.Combine(dossier, "factures"), "facture-??.pdf")
        .ToDictionary(chemin => Path.GetFileName(chemin), File.ReadAllBytes);

    private readonly Dictionary<string, DonneesFacture> _donnees = JsonSerializer
        .Deserialize<JsonElement[]>(File.ReadAllBytes(Path.Combine(dossier, "bonnes-reponses.json")))!
        .ToDictionary(
            facture => facture.GetProperty("fichier").GetString()!,
            facture => facture.Deserialize<DonneesFacture>(JsonSerializerOptions.Web)!);

    public byte[] BonsCommande { get; } = File.ReadAllBytes(Path.Combine(dossier, "bons-commande.csv"));

    public byte[] LireFacture(string nomFichier) => _factures[nomFichier];

    public DonneesFacture DonneesConnues(string nomFichier) => _donnees[nomFichier];

    public Task<string> EnregistrerAsync(byte[] contenu, CancellationToken ct) =>
        Task.FromResult(_factures.Single(f => f.Value.AsSpan().SequenceEqual(contenu)).Key);

    public Task<byte[]?> LireAsync(string cle, CancellationToken ct) => Task.FromResult(_factures.GetValueOrDefault(cle));

    public Task SupprimerAsync(string cle, CancellationToken ct) => Task.CompletedTask;
}
