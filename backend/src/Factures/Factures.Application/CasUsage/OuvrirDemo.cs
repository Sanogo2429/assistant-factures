using Factures.Application.Dtos;
using Factures.Application.Interfaces;

namespace Factures.Application.CasUsage;

/// <summary>Donne au visiteur son espace, avec les bons de commande de test. Il garde le sien s'il en a déjà un.</summary>
public sealed class OuvrirDemo(
    IEspacesDemo espaces, IEspaceCourant courant, IExemplesDemo exemples, ImporterBonsCommande importer)
{
    public async Task<AccesDemoDto> OuvrirAsync(string? jeton, CancellationToken ct) =>
        await espaces.TrouverAsync(jeton, ct) is { } espace ? new(jeton!, espace.ExpireLe) : await CreerAsync(ct);

    /// <summary>Efface tout et repart avec un nouvel espace, pour 24 heures.</summary>
    public async Task<AccesDemoDto> RecommencerAsync(string? jeton, CancellationToken ct)
    {
        if (await espaces.TrouverAsync(jeton, ct) is { } ancien)
        {
            await espaces.SupprimerAsync(ancien.Id, ct);
        }
        return await CreerAsync(ct);
    }

    private async Task<AccesDemoDto> CreerAsync(CancellationToken ct)
    {
        // Ici aussi, et pas seulement à heure fixe : l'hébergeur endort l'application quand personne ne vient.
        await espaces.PurgerAsync(ct);
        var (jeton, espace) = espaces.Ajouter();
        courant.Choisir(espace.Id);
        // Enregistre l'espace et ses bons en une seule fois.
        await importer.ExecuterAsync(exemples.BonsCommande, ct);
        return new(jeton, espace.ExpireLe);
    }
}
