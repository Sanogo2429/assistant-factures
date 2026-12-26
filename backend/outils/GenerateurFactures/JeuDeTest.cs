namespace GenerateurFactures;

/// <summary>
/// 10 factures par modèle : 4 correctes (dont un scan) et 6 avec une erreur volontaire.
/// Les bons sont ceux de donnees-test/bons-commande.csv.
/// </summary>
internal static class JeuDeTest
{
    private static readonly Fournisseur
        Papeterie = new("Papeterie Lumière", "8 place du Marché", "38000 Grenoble", "111 222 333 00011", 20m),
        Electricite = new("Électricité Morel SARL", "27 avenue Volta", "42000 Saint-Étienne", "222 333 444 00022", 20m),
        Nettoyage = new("Nettoyage Clairval", "3 impasse des Lilas", "69100 Villeurbanne", "333 444 555 00033", 20m),
        Transports = new("Transports Vasseur & Fils", "ZI Nord, lot 14", "01000 Bourg-en-Bresse", "444 555 666 00044", 20m),
        Informatique = new("Informatique Boréale", "50 cours Ampère", "69003 Lyon", "555 666 777 00055", 20m),
        Traiteur = new("Traiteur Les Saveurs", "2 quai Gourmand", "69005 Lyon", "666 777 888 00066", 10m),
        Menuiserie = new("Menuiserie Tillier", "Route des Scieries", "01200 Bellegarde", "777 888 999 00077", 20m);

    public static IEnumerable<Facture> Creer() =>
    [
        .. Serie('A', 1,
            [
                new(Papeterie, "PL-2026-0141", "BC-2026-001", 248.50m),
                new(Papeterie, "PL-2026-0158", "BC-2026-002", 1120.00m),
                new(Electricite, "FA26-0087", "BC-2026-003", 3450.00m),
                new(Electricite, "FA26-0093", "BC-2026-004", 890.75m)
            ],
            autreBon: ("BC-2026-005", 600.00m)),
        .. Serie('B', 11,
            [
                new(Nettoyage, "2026/0312", "BC-2026-005", 600.00m),
                new(Nettoyage, "2026/0345", "BC-2026-006", 600.00m),
                new(Transports, "TV-20260045", "BC-2026-007", 1875.40m),
                new(Transports, "TV-20260052", "BC-2026-008", 432.10m)
            ],
            autreBon: ("BC-2026-001", 248.50m)),
        .. Serie('C', 21,
            [
                new(Informatique, "INV-7781", "BC-2026-009", 5290.00m),
                new(Informatique, "INV-7802", "BC-2026-010", 149.90m),
                new(Traiteur, "T2026-55", "BC-2026-011", 765.00m),
                new(Menuiserie, "10427", "BC-2026-012", 2340.00m)
            ],
            autreBon: ("BC-2026-006", 600.00m))
    ];

    private sealed record Commande(Fournisseur Fournisseur, string Numero, string Bon, decimal Ht);

    private static IEnumerable<Facture> Serie(
        char modele, int premier, Commande[] c, (string Bon, decimal Ht) autreBon)
    {
        var rang = 0;
        // Déposée deux fois : les deux exemplaires doivent être signalés.
        var premiere = Creer(c[0], alertes: "Doublon");
        yield return premiere;
        yield return Creer(c[1]);
        yield return Creer(c[2]);
        yield return Creer(c[3], scan: true);
        yield return premiere with { Fichier = Nom(premier + rang++) };
        yield return Creer(c[1] with { Numero = c[1].Numero + "1" }, erreurTtc: 10m, alertes: "TotalIncoherent");
        yield return Creer(c[2] with { Numero = c[2].Numero + "2", Ht = c[2].Ht + 85.30m }, alertes: "EcartMontant");
        yield return Creer(c[3] with { Numero = c[3].Numero + "3", Bon = $"BC-2026-9{premier:00}" }, alertes: "BonInconnu");
        yield return Creer(c[1] with { Numero = c[1].Numero + "4" }, sansBon: true, alertes: "BonAbsent");
        yield return Creer(c[2] with { Numero = c[2].Numero + "5", Bon = autreBon.Bon, Ht = autreBon.Ht }, alertes: "MauvaisFournisseur");

        string Nom(int numero) => $"facture-{numero:00}.pdf";

        Facture Creer(Commande commande, decimal erreurTtc = 0, bool sansBon = false, bool scan = false, params string[] alertes)
        {
            var tva = decimal.Round(commande.Ht * commande.Fournisseur.TauxTva / 100, 2, MidpointRounding.AwayFromZero);
            var numero = premier + rang++;
            return new Facture(
                Nom(numero), modele, commande.Fournisseur, commande.Numero,
                new DateOnly(2026, 2, 3).AddDays((numero * 7) % 60 + (modele - 'A')),
                sansBon ? null : commande.Bon, commande.Ht, tva, commande.Ht + tva + erreurTtc, alertes, scan);
        }
    }
}
