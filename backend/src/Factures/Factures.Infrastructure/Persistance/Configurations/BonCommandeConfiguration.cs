using Factures.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Factures.Infrastructure.Persistance.Configurations;

internal sealed class BonCommandeConfiguration : IEntityTypeConfiguration<BonCommande>
{
    public void Configure(EntityTypeBuilder<BonCommande> bon)
    {
        bon.ToTable("bons_commande");
        bon.HasKey(b => b.Id);
        bon.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();
        bon.Property(b => b.Numero).HasColumnName("numero").HasMaxLength(Saisie.LongueurMax);
        bon.Property(b => b.CleNumero).HasColumnName("cle_numero");
        bon.Property(b => b.Fournisseur).HasColumnName("fournisseur").HasMaxLength(Saisie.LongueurMax);
        bon.Property(b => b.MontantHt).HasColumnName("montant_ht");

        // Unique, contrairement aux factures : dans un espace, un numéro désigne un seul bon.
        bon.Property<Guid>(FacturesDbContext.EspaceId).HasColumnName("espace_id");
        bon.HasIndex(FacturesDbContext.EspaceId, nameof(BonCommande.CleNumero)).IsUnique().HasDatabaseName("ux_bons_commande_numero");
    }
}
