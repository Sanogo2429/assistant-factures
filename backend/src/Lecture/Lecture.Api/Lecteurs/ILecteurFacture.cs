namespace Lecture.Api.Lecteurs;

public interface ILecteurFacture
{
    /// <summary>
    /// Lit une facture. Un champ illisible ou douteux reste null, et un document entièrement illisible
    /// donne des champs vides : ce n'est pas une erreur.
    /// </summary>
    /// <exception cref="LectureImpossibleException">Le lecteur est en panne : on ne sait rien du document.</exception>
    Task<FactureLue> LireAsync(Document document, CancellationToken ct);
}

public sealed record Document(byte[] Contenu, string TypeContenu);

public sealed record FactureLue
{
    public static readonly FactureLue Vide = new();

    public string? Fournisseur { get; init; }
    public string? Numero { get; init; }
    public DateOnly? Date { get; init; }
    public string? NumeroBonCommande { get; init; }
    public decimal? MontantHt { get; init; }
    public decimal? MontantTva { get; init; }
    public decimal? MontantTtc { get; init; }
}

public sealed class LectureImpossibleException(string message, Exception? cause = null) : Exception(message, cause);
