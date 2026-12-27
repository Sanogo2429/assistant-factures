using System.Globalization;

namespace Factures.Domain;

/// <summary>
/// Ce que la facture seule ne sait pas : le bon trouvé avec son numéro (null si aucun)
/// et l'existence d'une autre facture identique (voir <see cref="Facture.EstDoublonDe"/>).
/// </summary>
/// <param name="MemeFichier">Autre dépôt du même fichier (voir <see cref="Facture.TrouverMemeFichier"/>), ou null.</param>
public sealed record ContexteControle(BonCommande? Bon, bool EstDoublon, AutreDepot? MemeFichier = null);

/// <param name="Anterieur">Vrai si cet autre dépôt a eu lieu avant celui de la facture contrôlée.</param>
public sealed record AutreDepot(DateTimeOffset DeposeeLe, bool Anterieur);

/// <summary>Compare une facture à elle-même et à son bon de commande.</summary>
public static class ControleFacture
{
    public const decimal Tolerance = 0.02m;

    // Défini ici plutôt qu'avec la culture fr-FR, qui n'existe pas dans certaines images Docker.
    private static readonly NumberFormatInfo FormatMontant = new() { NumberDecimalSeparator = "," };

    public static IReadOnlyList<Alerte> Controler(DonneesFacture facture, ContexteControle contexte)
    {
        var bon = contexte.Bon;
        if (bon is not null && bon.CleNumero != CleComparaison.Numero(facture.NumeroBonCommande))
        {
            throw new ArgumentException("Le bon fourni n'est pas celui indiqué sur la facture.", nameof(contexte));
        }

        var alertes = new List<Alerte>();
        ControlerChamps(facture, alertes);
        ControlerTotal(facture, alertes);

        if (contexte.EstDoublon)
        {
            alertes.Add(new(TypeAlerte.Doublon, ChampFacture.Numero,
                $"La facture {facture.Numero} de {facture.Fournisseur} existe déjà."));
        }

        // Marche aussi pour un scan, dont aucun champ n'est lu : on compare les fichiers, pas leur contenu.
        if (contexte.MemeFichier is { } autre)
        {
            alertes.Add(new(TypeAlerte.FichierDejaDepose, null,
                $"Ce fichier a {(autre.Anterieur ? "déjà" : "de nouveau")} été déposé le {HeureParis.Afficher(autre.DeposeeLe)}."));
        }

        ControlerBon(facture, bon, alertes);
        return alertes;
    }

    private static void ControlerChamps(DonneesFacture facture, List<Alerte> alertes)
    {
        // Le bon de commande n'est pas ici : son absence a sa propre alerte, BonAbsent.
        Verifier(facture.Fournisseur, ChampFacture.Fournisseur, "Le fournisseur est manquant.");
        Verifier(facture.Numero, ChampFacture.Numero, "Le numéro de facture est manquant.");
        Verifier(facture.Date, ChampFacture.Date, "La date est manquante.");
        Verifier(facture.MontantHt, ChampFacture.MontantHt, "Le montant HT est manquant.");
        Verifier(facture.MontantTva, ChampFacture.MontantTva, "Le montant de la TVA est manquant.");
        Verifier(facture.MontantTtc, ChampFacture.MontantTtc, "Le montant TTC est manquant.");

        void Verifier(object? valeur, ChampFacture champ, string message)
        {
            if (valeur is null)
            {
                alertes.Add(new(TypeAlerte.ChampManquant, champ, message));
            }
        }
    }

    private static void ControlerTotal(DonneesFacture facture, List<Alerte> alertes)
    {
        if (facture is not { MontantHt: { } ht, MontantTva: { } tva, MontantTtc: { } ttc })
        {
            return;
        }

        if (Math.Abs(ht + tva - ttc) > Tolerance)
        {
            alertes.Add(new(TypeAlerte.TotalIncoherent, ChampFacture.MontantTtc,
                $"HT + TVA = {Euros(ht + tva)}, mais le TTC indiqué est {Euros(ttc)}."));
        }
    }

    private static void ControlerBon(DonneesFacture facture, BonCommande? bon, List<Alerte> alertes)
    {
        if (facture.NumeroBonCommande is null)
        {
            alertes.Add(new(TypeAlerte.BonAbsent, ChampFacture.BonCommande,
                "Aucun bon de commande n'est indiqué sur la facture."));
            return;
        }

        if (bon is null)
        {
            alertes.Add(new(TypeAlerte.BonInconnu, ChampFacture.BonCommande,
                $"Le bon de commande {facture.NumeroBonCommande} n'existe pas."));
            return;
        }

        if (facture.Fournisseur is not null
            && CleComparaison.Fournisseur(facture.Fournisseur) != CleComparaison.Fournisseur(bon.Fournisseur))
        {
            alertes.Add(new(TypeAlerte.MauvaisFournisseur, ChampFacture.Fournisseur,
                $"Le bon {bon.Numero} est au nom de {bon.Fournisseur}, pas de {facture.Fournisseur}."));
        }

        if (facture.MontantHt is { } ht && Math.Abs(ht - bon.MontantHt) > Tolerance)
        {
            alertes.Add(new(TypeAlerte.EcartMontant, ChampFacture.MontantHt,
                $"Le HT facturé est {Euros(ht)}, mais le bon {bon.Numero} prévoit {Euros(bon.MontantHt)}."));
        }
    }

    private static string Euros(decimal montant) => montant.ToString("0.00", FormatMontant) + " €";
}
