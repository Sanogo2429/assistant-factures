namespace Lecture.Api.Tests;

/// <summary>Les PDF de donnees-test/factures.</summary>
internal static class FaussesFactures
{
    public static byte[] Lire(int numero)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var chemin = Path.Combine(d.FullName, "donnees-test", "factures", $"facture-{numero:00}.pdf");
            if (File.Exists(chemin))
            {
                return File.ReadAllBytes(chemin);
            }
        }
        throw new FileNotFoundException("Lancez GenerateurFactures.");
    }
}
