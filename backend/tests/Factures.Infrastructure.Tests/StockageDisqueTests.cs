using Factures.Infrastructure.Stockage;

namespace Factures.Infrastructure.Tests;

public sealed class StockageDisqueTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), $"stockage-test-{Guid.NewGuid():N}");
    private readonly StockageDisque _stockage;

    public StockageDisqueTests() => _stockage = new StockageDisque(_dossier);

    public void Dispose()
    {
        if (Directory.Exists(_dossier))
        {
            Directory.Delete(_dossier, recursive: true);
        }
    }

    [Fact]
    public async Task Enregistrer_lire_puis_supprimer()
    {
        var cle = await _stockage.EnregistrerAsync([1, 2, 3], default);
        Assert.Equal([1, 2, 3], await _stockage.LireAsync(cle, default));

        await _stockage.SupprimerAsync(cle, default);

        Assert.Null(await _stockage.LireAsync(cle, default));
        await _stockage.SupprimerAsync(cle, default);
    }

    [Theory]
    [InlineData("../secret")]
    [InlineData(@"C:\Windows\win.ini")]
    [InlineData("")]
    public async Task Une_cle_qui_n_est_pas_la_notre_est_refusee(string cle) =>
        await Assert.ThrowsAsync<ArgumentException>(() => _stockage.LireAsync(cle, default));
}
