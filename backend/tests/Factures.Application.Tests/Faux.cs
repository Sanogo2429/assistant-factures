using Factures.Application.CasUsage;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Domain;

namespace Factures.Application.Tests;

/// <summary>
/// Base en mémoire. Comme une vraie base, elle ne renvoie que ce qui a été enregistré :
/// un ajout reste invisible jusqu'à SaveChangesAsync.
/// </summary>
internal sealed class FausseBase : IFactureRepository, IBonCommandeRepository, IUnitOfWork
{
    private readonly List<Facture> _facturesEnAttente = [];
    private readonly List<BonCommande> _bonsEnAttente = [];

    public List<Facture> Factures { get; } = [];
    public List<BonCommande> Bons { get; } = [];
    public int Enregistrements { get; private set; }
    public bool EnPanne { get; set; }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        if (EnPanne)
        {
            throw new InvalidOperationException("Base en panne");
        }
        Factures.AddRange(_facturesEnAttente);
        Bons.AddRange(_bonsEnAttente);
        _facturesEnAttente.Clear();
        _bonsEnAttente.Clear();
        Enregistrements++;
        return Task.CompletedTask;
    }

    void IFactureRepository.Ajouter(Facture facture) => _facturesEnAttente.Add(facture);
    void IBonCommandeRepository.Ajouter(BonCommande bon) => _bonsEnAttente.Add(bon);

    Task<Facture?> IFactureRepository.ObtenirAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Factures.SingleOrDefault(f => f.Id == id));

    Task<IReadOnlyList<Facture>> IFactureRepository.ListerAsync(StatutFacture? statut, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Facture>>([.. Factures.Where(f => statut is null || f.Statut == statut)]);

    Task<IReadOnlyList<Facture>> IFactureRepository.ListerParClesAsync(
        string cleFournisseur, string cleNumero, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Facture>>(
            [.. Factures.Where(f => f.CleFournisseur == cleFournisseur && f.CleNumero == cleNumero)]);

    Task<IReadOnlyList<Facture>> IFactureRepository.ListerParEmpreinteAsync(string empreinteFichier, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Facture>>([.. Factures.Where(f => f.EmpreinteFichier == empreinteFichier)]);

    Task<BonCommande?> IBonCommandeRepository.ObtenirParCleAsync(string cleNumero, CancellationToken ct) =>
        Task.FromResult(Bons.SingleOrDefault(b => b.CleNumero == cleNumero));

    Task<IReadOnlyList<BonCommande>> IBonCommandeRepository.ListerParClesAsync(
        IReadOnlyCollection<string> clesNumero, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<BonCommande>>([.. Bons.Where(b => clesNumero.Contains(b.CleNumero))]);

    Task<IReadOnlyList<BonCommande>> IBonCommandeRepository.ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<BonCommande>>([.. Bons]);
}

internal sealed class FausseLecture : ILectureClient
{
    public DonneesFacture Donnees { get; set; } = Scenario.Donnees;
    public bool EnPanne { get; set; }
    public int Appels { get; private set; }

    public Task<DonneesFacture> LireAsync(byte[] contenu, string typeContenu, CancellationToken ct)
    {
        Appels++;
        return EnPanne ? throw new LectureIndisponibleException("Service arrêté") : Task.FromResult(Donnees);
    }
}

internal sealed class FauxStockage : IStockageDocuments
{
    public Dictionary<string, byte[]> Fichiers { get; } = [];

    public Task<string> EnregistrerAsync(byte[] contenu, CancellationToken ct)
    {
        var cle = Guid.NewGuid().ToString();
        Fichiers[cle] = contenu;
        return Task.FromResult(cle);
    }

    public Task<byte[]?> LireAsync(string cle, CancellationToken ct) => Task.FromResult(Fichiers.GetValueOrDefault(cle));

    public Task SupprimerAsync(string cle, CancellationToken ct)
    {
        Fichiers.Remove(cle);
        return Task.CompletedTask;
    }
}

internal sealed class HorlogeFixe : TimeProvider
{
    public DateTimeOffset Maintenant { get; set; } = new(2026, 3, 10, 9, 30, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Maintenant;
}

/// <summary>L'application complète, branchée sur les fausses implémentations.</summary>
internal sealed class Scenario
{
    public static readonly CancellationToken Ct = CancellationToken.None;
    public static readonly byte[] Pdf = [.. "%PDF-1.7 contenu"u8];

    public static readonly DonneesFacture Donnees = new()
    {
        Fournisseur = "Dupont SARL",
        Numero = "FA-001",
        Date = new DateOnly(2026, 3, 1),
        NumeroBonCommande = "BC-100",
        MontantHt = 100m,
        MontantTva = 20m,
        MontantTtc = 120m
    };

    public FausseBase Base { get; } = new();
    public FausseLecture Lecture { get; } = new();
    public FauxStockage Stockage { get; } = new();
    public HorlogeFixe Horloge { get; } = new();

    public Scenario(bool avecBon = true)
    {
        if (avecBon)
        {
            Base.Bons.Add(new BonCommande("BC-100", "Dupont SARL", 100m));
        }
    }

    private ControleurFactures Controleur => new(Base, Base);
    public DeposerFacture Deposer => new(Lecture, Stockage, Base, Controleur, Base, Horloge);
    public ConsulterFactures Consulter => new(Base, Stockage);
    public CorrigerFacture Corriger => new(Base, Controleur, Base);
    public ValiderFacture Valider => new(Base, Controleur, Base, Horloge);
    public RejeterFacture Rejeter => new(Base, Controleur, Base, Horloge);
    public ExporterFactures Exporter => new(Base, Horloge);
    public ImporterBonsCommande Importer => new(Base, Base, Controleur, Base);

    /// <summary>Chaque dépôt a son propre fichier, sauf si <paramref name="contenu"/> est donné.</summary>
    public async Task<Guid> DeposerAsync(DonneesFacture? donnees = null, byte[]? contenu = null)
    {
        Lecture.Donnees = donnees ?? Donnees;
        contenu ??= [.. Pdf, .. Guid.NewGuid().ToByteArray()];
        return (await Deposer.ExecuterAsync("facture.pdf", contenu, Ct)).Id;
    }

    public async Task<TypeAlerte[]> AlertesAsync(Guid id) =>
        [.. (await Consulter.ObtenirAsync(id, Ct)).Alertes.Select(a => a.Type)];
}
