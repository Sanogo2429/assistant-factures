namespace Factures.Domain;

public sealed class Facture
{
    private List<Alerte> _alertes = [];

    public Facture(
        DonneesFacture donnees, DocumentOrigine document, string empreinteFichier, DateTimeOffset deposeeLe)
    {
        Id = Guid.CreateVersion7();
        Document = document;
        EmpreinteFichier = empreinteFichier;
        DeposeeLe = Horodater(deposeeLe);
        Statut = StatutFacture.AVerifier;
        Donnees = donnees;
        CleFournisseur = CleComparaison.Fournisseur(donnees.Fournisseur);
        CleNumero = CleComparaison.Numero(donnees.Numero);
    }

    // Utilisé par EF Core pour relire une facture enregistrée.
    private Facture()
    {
        Donnees = null!;
        Document = null!;
    }

    public Guid Id { get; private set; }

    /// <summary>Change à chaque enregistrement. Sert à repérer deux modifications simultanées.</summary>
    public uint Version { get; private set; }

    public DonneesFacture Donnees { get; private set; }
    public DocumentOrigine Document { get; private set; }
    public DateTimeOffset DeposeeLe { get; private set; }

    public StatutFacture Statut { get; private set; }
    public string? Motif { get; private set; }
    public DateTimeOffset? DecideeLe { get; private set; }

    /// <summary>Clés enregistrées en base pour y chercher les doublons.</summary>
    public string? CleFournisseur { get; private set; }
    public string? CleNumero { get; private set; }

    /// <summary>SHA-256 du fichier. Null pour les factures déposées avant l'ajout de ce contrôle.</summary>
    public string? EmpreinteFichier { get; private set; }

    /// <summary>Alertes du dernier contrôle. Une fois la décision prise, elles ne changent plus.</summary>
    public IReadOnlyList<Alerte> Alertes => _alertes.AsReadOnly();

    /// <summary>
    /// Une facture rejetée ne compte pas : sinon, rejeter le doublon laisserait l'alerte sur l'original.
    /// </summary>
    public bool EstDoublonDe(Facture autre) =>
        Id != autre.Id
        && autre.Statut != StatutFacture.Rejetee
        && CleFournisseur is not null && CleFournisseur == autre.CleFournisseur
        && CleNumero is not null && CleNumero == autre.CleNumero;

    /// <summary>
    /// Cherche le plus ancien autre dépôt du même fichier. Comme pour les doublons, une facture rejetée ne compte pas.
    /// </summary>
    public AutreDepot? TrouverMemeFichier(IEnumerable<Facture> autres) =>
        autres
            .Where(f => f.Id != Id && f.Statut != StatutFacture.Rejetee
                        && EmpreinteFichier is not null && f.EmpreinteFichier == EmpreinteFichier)
            .OrderBy(f => f.DeposeeLe)
            .Select(f => new AutreDepot(f.DeposeeLe, f.DeposeeLe <= DeposeeLe))
            .FirstOrDefault();

    /// <summary>Remplace les données lues. À faire suivre d'un <see cref="Controler"/>.</summary>
    public void Corriger(DonneesFacture donnees)
    {
        ExigerAVerifier();
        Donnees = donnees;
        CleFournisseur = CleComparaison.Fournisseur(donnees.Fournisseur);
        CleNumero = CleComparaison.Numero(donnees.Numero);
        _alertes = [];
    }

    public void Controler(ContexteControle contexte)
    {
        ExigerAVerifier();
        _alertes = [.. ControleFacture.Controler(Donnees, contexte)];
    }

    /// <summary>
    /// Refait toujours le contrôle : un doublon a pu arriver depuis le précédent.
    /// Un motif permet d'accepter une alerte, sauf un champ manquant : il faut d'abord le compléter.
    /// </summary>
    public void Valider(ContexteControle contexte, string? motif, DateTimeOffset maintenant)
    {
        Controler(contexte);
        if (_alertes.Any(a => a.Type == TypeAlerte.ChampManquant))
        {
            throw new RegleMetierException("Complétez les champs manquants avant de valider la facture.");
        }
        if (_alertes.Count > 0 && string.IsNullOrWhiteSpace(motif))
        {
            throw new RegleMetierException("Un motif est obligatoire pour valider une facture avec des alertes.");
        }

        Decider(StatutFacture.Validee, motif, maintenant);
    }

    public void Rejeter(string? motif, DateTimeOffset maintenant)
    {
        ExigerAVerifier();
        if (string.IsNullOrWhiteSpace(motif))
        {
            throw new RegleMetierException("Un motif est obligatoire pour rejeter une facture.");
        }

        Decider(StatutFacture.Rejetee, motif, maintenant);
    }

    private void Decider(StatutFacture statut, string? motif, DateTimeOffset maintenant)
    {
        Statut = statut;
        // PostgreSQL refuse le caractère nul dans un texte.
        Motif = string.IsNullOrWhiteSpace(motif) ? null : motif.Replace("\0", "").Trim();
        DecideeLe = Horodater(maintenant);
    }

    /// <summary>
    /// Heure UTC, à la microseconde comme PostgreSQL : sinon, l'heure relue diffère de celle d'origine.
    /// </summary>
    private static DateTimeOffset Horodater(DateTimeOffset instant)
    {
        var utc = instant.ToUniversalTime();
        return utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    private void ExigerAVerifier()
    {
        if (Statut != StatutFacture.AVerifier)
        {
            throw new FactureDejaTraiteeException();
        }
    }
}
