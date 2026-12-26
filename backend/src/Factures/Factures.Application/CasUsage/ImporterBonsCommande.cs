using System.Globalization;
using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Domain;

namespace Factures.Application.CasUsage;

/// <summary>
/// Importe un CSV « numero;fournisseur;montant_ht ». Un bon déjà connu est mis à jour.
/// À la moindre erreur, rien n'est importé : pas de fichier à moitié pris en compte.
/// </summary>
public sealed class ImporterBonsCommande(
    IBonCommandeRepository bons,
    IFactureRepository factures,
    ControleurFactures controleur,
    IUnitOfWork unitOfWork)
{
    public async Task<ResultatImportDto> ExecuterAsync(byte[] contenu, CancellationToken ct)
    {
        var importes = Analyser(Csv.Decoder(contenu));
        var connus = (await bons.ListerParClesAsync(importes.Keys, ct)).ToDictionary(b => b.CleNumero);

        var aJour = new Dictionary<string, BonCommande>();
        foreach (var (cle, importe) in importes)
        {
            if (connus.TryGetValue(cle, out var connu))
            {
                connu.Modifier(importe.Fournisseur, importe.MontantHt);
                aJour[cle] = connu;
            }
            else
            {
                bons.Ajouter(importe);
                aJour[cle] = importe;
            }
        }

        await RecontrolerFacturesAsync(aJour, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new ResultatImportDto(importes.Count - connus.Count, connus.Count);
    }

    /// <summary>Une facture en attente de son bon doit perdre son alerte dès que le bon arrive.</summary>
    private async Task RecontrolerFacturesAsync(Dictionary<string, BonCommande> bonsAJour, CancellationToken ct)
    {
        foreach (var facture in await factures.ListerAsync(StatutFacture.AVerifier, ct))
        {
            if (CleComparaison.Numero(facture.Donnees.NumeroBonCommande) is { } cle
                && bonsAJour.TryGetValue(cle, out var bon))
            {
                facture.Controler(new ContexteControle(bon, await controleur.EstDoublonAsync(facture, ct)));
            }
        }
    }

    private static Dictionary<string, BonCommande> Analyser(string texte)
    {
        var lignes = Csv.Lire(texte);
        var entetes = lignes.Count == 0 ? [] : lignes[0].Select(CleComparaison.Fournisseur).ToList();
        int iNumero = entetes.IndexOf("NUMERO"),
            iFournisseur = entetes.IndexOf("FOURNISSEUR"),
            iMontant = entetes.IndexOf("MONTANTHT");
        if (iNumero < 0 || iFournisseur < 0 || iMontant < 0)
        {
            throw new ImportInvalideException(
                ["La première ligne doit contenir les colonnes numero;fournisseur;montant_ht."]);
        }

        var resultat = new Dictionary<string, BonCommande>();
        var erreurs = new List<string>();
        for (var i = 1; i < lignes.Count; i++)
        {
            var ligne = lignes[i];
            if (ligne.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            if (ligne.Length != entetes.Count)
            {
                erreurs.Add($"Ligne {i + 1} : {entetes.Count} colonnes attendues, {ligne.Length} trouvées.");
                continue;
            }
            if (!TryLireMontant(ligne[iMontant], out var montant))
            {
                erreurs.Add($"Ligne {i + 1} : montant illisible « {ligne[iMontant]} ».");
                continue;
            }

            try
            {
                var bon = new BonCommande(ligne[iNumero], ligne[iFournisseur], montant);
                if (!resultat.TryAdd(bon.CleNumero, bon))
                {
                    erreurs.Add($"Ligne {i + 1} : le bon {bon.Numero} est présent plusieurs fois.");
                }
            }
            catch (RegleMetierException e)
            {
                erreurs.Add($"Ligne {i + 1} : {e.Message}");
            }
        }

        if (erreurs.Count == 0 && resultat.Count == 0)
        {
            erreurs.Add("Le fichier ne contient aucun bon de commande.");
        }
        return erreurs.Count == 0 ? resultat : throw new ImportInvalideException(erreurs);
    }

    /// <summary>
    /// Accepte « 1 234,56 » et « 1234.56 ». Refuse plus de deux décimales : « 1,234 » est ambigu
    /// (mille deux cent trente-quatre, ou un virgule deux ?), et on ne devine pas un montant.
    /// </summary>
    private static bool TryLireMontant(string texte, out decimal montant)
    {
        var compact = string.Concat(texte.Where(c => !char.IsWhiteSpace(c))).Replace(',', '.');
        return decimal.TryParse(compact, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                   CultureInfo.InvariantCulture, out montant)
               && montant.Scale <= 2;
    }
}
