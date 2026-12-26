using System.Globalization;
using System.Text;
using Factures.Application.Dtos;
using Factures.Application.Interfaces;
using Factures.Application.Services;
using Factures.Domain;

namespace Factures.Application.CasUsage;

/// <summary>Exporte les factures validées, et elles seules, dans un CSV lisible par Excel en français.</summary>
public sealed class ExporterFactures(IFactureRepository factures, TimeProvider horloge)
{
    private static readonly NumberFormatInfo FormatMontant = new() { NumberDecimalSeparator = "," };

    public async Task<FichierDto> ExecuterAsync(CancellationToken ct)
    {
        var csv = new StringBuilder(Csv.EcrireLigne(
            "Fournisseur", "Numéro", "Date", "Bon de commande", "HT", "TVA", "TTC", "Validée le (UTC)", "Motif"));

        foreach (var facture in await factures.ListerAsync(StatutFacture.Validee, ct))
        {
            var d = facture.Donnees;
            csv.Append(Csv.EcrireLigne(
                Csv.TexteExterne(d.Fournisseur),
                Csv.TexteExterne(d.Numero),
                d.Date?.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture) ?? "",
                Csv.TexteExterne(d.NumeroBonCommande),
                Montant(d.MontantHt),
                Montant(d.MontantTva),
                Montant(d.MontantTtc),
                facture.DecideeLe?.ToString("dd'/'MM'/'yyyy HH':'mm", CultureInfo.InvariantCulture) ?? "",
                Csv.TexteExterne(facture.Motif)));
        }

        // Sans cette marque au début du fichier (BOM), Excel affiche mal les accents.
        byte[] contenu = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(csv.ToString())];
        return new FichierDto($"factures-validees-{horloge.GetUtcNow():yyyy-MM-dd}.csv", "text/csv", contenu);
    }

    private static string Montant(decimal? montant) => montant?.ToString("0.00", FormatMontant) ?? "";
}
