using System.Globalization;

namespace GenerateurFactures;

/// <summary>Trois mises en page différentes. Les règles de LecteurLocal n'ont été écrites qu'avec A et B.</summary>
internal static class Modeles
{
    private static readonly NumberFormatInfo Francais =
        new() { NumberDecimalSeparator = ",", NumberGroupSeparator = " " };

    private static readonly string[] Mois =
    [
        "janvier", "février", "mars", "avril", "mai", "juin",
        "juillet", "août", "septembre", "octobre", "novembre", "décembre"
    ];

    public static void Dessiner(IDessin d, Facture f)
    {
        switch (f.Modele)
        {
            case 'A': ModeleA(d, f); break;
            case 'B': ModeleB(d, f); break;
            case 'C': ModeleC(d, f); break;
            default: throw new ArgumentOutOfRangeException(nameof(f), f.Modele, "Modèle inconnu");
        }
    }

    private static string Montant(decimal m) => m.ToString("#,0.00", Francais);
    private static string Taux(decimal t) => t.ToString("0.##", Francais) + " %";
    private static string Barres(DateOnly j) => j.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);

    /// <summary>Classique : « libellé : valeur » en haut à droite, totaux en bas à droite.</summary>
    private static void ModeleA(IDessin d, Facture f)
    {
        d.Texte(50, 62, 17, f.Fournisseur.Nom, gras: true);
        d.Texte(50, 80, 9, f.Fournisseur.Adresse);
        d.Texte(50, 93, 9, f.Fournisseur.Ville);
        d.Texte(50, 106, 9, $"SIRET : {f.Fournisseur.Siret}");

        d.Texte(545, 62, 14, "FACTURE", gras: true, aDroite: true);
        d.Texte(360, 92, 10, $"Facture N° : {f.Numero}");
        d.Texte(360, 107, 10, $"Date : {Barres(f.Date)}");
        d.Texte(360, 122, 10, $"Échéance : {Barres(f.Date.AddDays(30))}");
        if (f.Bon is not null)
        {
            d.Texte(360, 137, 10, $"Bon de commande : {f.Bon}");
        }

        d.Texte(360, 180, 10, "Atelier Démo SAS", gras: true);
        d.Texte(360, 194, 10, "12 rue de l'Exemple");
        d.Texte(360, 208, 10, "69000 Lyon");

        d.Trait(50, 250, 545, 250);
        d.Texte(50, 265, 10, "Désignation", gras: true);
        d.Texte(380, 265, 10, "Qté", gras: true, aDroite: true);
        d.Texte(545, 265, 10, "Total HT", gras: true, aDroite: true);
        d.Trait(50, 272, 545, 272);
        var y = 290;
        foreach (var (libelle, quantite, total) in f.Articles)
        {
            d.Texte(50, y, 10, libelle);
            d.Texte(380, y, 10, quantite.ToString(), aDroite: true);
            d.Texte(545, y, 10, $"{Montant(total)} €", aDroite: true);
            y += 18;
        }

        d.Trait(360, 400, 545, 400);
        d.Texte(360, 418, 10, "Total HT");
        d.Texte(545, 418, 10, $"{Montant(f.Ht)} €", aDroite: true);
        d.Texte(360, 434, 10, $"TVA {Taux(f.Fournisseur.TauxTva)}");
        d.Texte(545, 434, 10, $"{Montant(f.Tva)} €", aDroite: true);
        d.Texte(360, 454, 12, "Total TTC", gras: true);
        d.Texte(545, 454, 12, $"{Montant(f.Ttc)} €", gras: true, aDroite: true);

        d.Texte(50, 790, 8, "Pénalités de retard : 3 fois le taux légal. Indemnité forfaitaire de recouvrement : 40,00 €.");
    }

    /// <summary>Moderne : les libellés sont au-dessus des valeurs, l'émetteur est dans un cadre.</summary>
    private static void ModeleB(IDessin d, Facture f)
    {
        d.Texte(40, 60, 24, "Facture", gras: true);
        d.Trait(40, 72, 555, 72);

        d.Texte(40, 95, 8, "ÉMETTEUR");
        d.Texte(40, 110, 11, f.Fournisseur.Nom, gras: true);
        d.Texte(40, 124, 9, f.Fournisseur.Adresse);
        d.Texte(40, 137, 9, f.Fournisseur.Ville);
        d.Texte(320, 95, 8, "CLIENT");
        d.Texte(320, 110, 11, "Atelier Démo SAS", gras: true);
        d.Texte(320, 124, 9, "12 rue de l'Exemple");
        d.Texte(320, 137, 9, "69000 Lyon");

        d.Trait(40, 165, 555, 165);
        d.Texte(40, 182, 8, "Numéro de facture");
        d.Texte(40, 197, 11, f.Numero);
        d.Texte(190, 182, 8, "Date d'émission");
        d.Texte(190, 197, 11, $"{f.Date.Day} {Mois[f.Date.Month - 1]} {f.Date.Year}");
        d.Texte(330, 182, 8, "Date d'échéance");
        var echeance = f.Date.AddDays(45);
        d.Texte(330, 197, 11, $"{echeance.Day} {Mois[echeance.Month - 1]} {echeance.Year}");
        if (f.Bon is not null)
        {
            d.Texte(460, 182, 8, "Réf. commande");
            d.Texte(460, 197, 11, f.Bon);
        }
        d.Trait(40, 210, 555, 210);

        d.Texte(40, 240, 8, "DESCRIPTION");
        d.Texte(555, 240, 8, "PRIX HT", aDroite: true);
        var y = 258;
        foreach (var (libelle, quantite, total) in f.Articles)
        {
            d.Texte(40, y, 10, $"{libelle} (x{quantite})");
            d.Texte(555, y, 10, $"{Montant(total)} EUR", aDroite: true);
            y += 20;
        }

        d.Trait(320, 330, 555, 330);
        d.Texte(320, 350, 10, "Montant HT");
        d.Texte(555, 350, 10, $"{Montant(f.Ht)} EUR", aDroite: true);
        d.Texte(320, 368, 10, $"Montant TVA ({Taux(f.Fournisseur.TauxTva)})");
        d.Texte(555, 368, 10, $"{Montant(f.Tva)} EUR", aDroite: true);
        d.Texte(320, 392, 13, "Net à payer TTC", gras: true);
        d.Texte(555, 392, 13, $"{Montant(f.Ttc)} EUR", gras: true, aDroite: true);

        d.Texte(40, 800, 8, $"{f.Fournisseur.Nom} - SIRET {f.Fournisseur.Siret} - Paiement par virement à 45 jours");
    }

    /// <summary>
    /// Logiciel de gestion : informations dans des cases, totaux sur une seule ligne.
    /// Mis de côté : ne pas adapter LecteurLocal à ce modèle, son score mesure une facture jamais vue.
    /// </summary>
    private static void ModeleC(IDessin d, Facture f)
    {
        d.Texte(45, 55, 15, f.Fournisseur.Nom, gras: true);
        d.Texte(45, 70, 9, $"{f.Fournisseur.Adresse} - {f.Fournisseur.Ville}");
        d.Texte(45, 82, 9, $"Siret {f.Fournisseur.Siret}");

        d.Texte(330, 110, 10, "Atelier Démo SAS");
        d.Texte(330, 123, 10, "12 rue de l'Exemple");
        d.Texte(330, 136, 10, "69000 LYON");

        d.Texte(45, 175, 16, "Facture", gras: true);
        d.Trait(45, 185, 550, 185);
        d.Texte(50, 198, 9, "Numéro", gras: true);
        d.Texte(170, 198, 9, "Date", gras: true);
        d.Texte(290, 198, 9, "Code client", gras: true);
        d.Texte(410, 198, 9, "Échéance", gras: true);
        d.Trait(45, 204, 550, 204);
        d.Texte(50, 217, 9, f.Numero);
        d.Texte(170, 217, 9, f.Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));
        d.Texte(290, 217, 9, "CL00417");
        d.Texte(410, 217, 9, f.Date.AddDays(30).ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));
        d.Trait(45, 224, 550, 224);
        if (f.Bon is not null)
        {
            d.Texte(45, 245, 9, $"Votre commande n° {f.Bon}");
        }

        d.Trait(45, 265, 550, 265);
        d.Texte(50, 278, 9, "Libellé", gras: true);
        d.Texte(400, 278, 9, "Quantité", gras: true, aDroite: true);
        d.Texte(545, 278, 9, "Montant HT", gras: true, aDroite: true);
        d.Trait(45, 284, 550, 284);
        var y = 299;
        foreach (var (libelle, quantite, total) in f.Articles)
        {
            d.Texte(50, y, 9, libelle);
            d.Texte(400, y, 9, quantite.ToString(), aDroite: true);
            d.Texte(545, y, 9, Montant(total), aDroite: true);
            y += 16;
        }

        d.Trait(45, 690, 550, 690);
        d.Texte(150, 704, 9, "Total HT", gras: true, aDroite: true);
        d.Texte(260, 704, 9, "Taux TVA", gras: true, aDroite: true);
        d.Texte(370, 704, 9, "Total TVA", gras: true, aDroite: true);
        d.Texte(545, 704, 9, "NET À PAYER", gras: true, aDroite: true);
        d.Trait(45, 710, 550, 710);
        d.Texte(150, 725, 9, Montant(f.Ht), aDroite: true);
        d.Texte(260, 725, 9, Taux(f.Fournisseur.TauxTva), aDroite: true);
        d.Texte(370, 725, 9, Montant(f.Tva), aDroite: true);
        d.Texte(545, 725, 11, $"{Montant(f.Ttc)} €", gras: true, aDroite: true);
        d.Trait(45, 735, 550, 735);

        d.Texte(45, 800, 7, "Aucun escompte pour paiement anticipé. Montants exprimés en euros.");
    }
}
