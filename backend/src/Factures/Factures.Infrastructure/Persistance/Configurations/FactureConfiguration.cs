using System.Text.Json;
using System.Text.Json.Serialization;
using Factures.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Factures.Infrastructure.Persistance.Configurations;

internal sealed class FactureConfiguration : IEntityTypeConfiguration<Facture>
{
    // Les types sont écrits en toutes lettres : la base reste lisible, et l'ordre des enums peut changer.
    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    public void Configure(EntityTypeBuilder<Facture> facture)
    {
        facture.ToTable("factures");
        facture.HasKey(f => f.Id);
        facture.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();

        // Colonne système « xmin » de PostgreSQL : elle change toute seule à chaque modification de la ligne.
        facture.Property(f => f.Version).IsRowVersion();

        facture.ComplexProperty(f => f.Donnees, d =>
        {
            d.Property(x => x.Fournisseur).HasColumnName("fournisseur").HasMaxLength(Saisie.LongueurMax);
            d.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(Saisie.LongueurMax);
            d.Property(x => x.Date).HasColumnName("date_facture");
            d.Property(x => x.NumeroBonCommande).HasColumnName("numero_bon_commande").HasMaxLength(Saisie.LongueurMax);
            d.Property(x => x.MontantHt).HasColumnName("montant_ht");
            d.Property(x => x.MontantTva).HasColumnName("montant_tva");
            d.Property(x => x.MontantTtc).HasColumnName("montant_ttc");
        });

        facture.Property<Guid>(FacturesDbContext.EspaceId).HasColumnName("espace_id");
        facture.Property(f => f.CleFournisseur).HasColumnName("cle_fournisseur");
        facture.Property(f => f.CleNumero).HasColumnName("cle_numero");
        // Volontairement non unique : un doublon est enregistré, avec son alerte.
        facture.HasIndex(FacturesDbContext.EspaceId, nameof(Facture.CleFournisseur), nameof(Facture.CleNumero))
            .HasDatabaseName("ix_factures_fournisseur_numero");

        // Non unique non plus : le même fichier redéposé est enregistré, avec son alerte.
        facture.Property(f => f.EmpreinteFichier).HasColumnName("document_sha256").HasMaxLength(64);
        facture.HasIndex(FacturesDbContext.EspaceId, nameof(Facture.EmpreinteFichier))
            .HasDatabaseName("ix_factures_document_sha256");

        facture.Property(f => f.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20);
        facture.Property(f => f.Motif).HasColumnName("motif");
        facture.Property(f => f.DeposeeLe).HasColumnName("deposee_le");
        facture.Property(f => f.DecideeLe).HasColumnName("decidee_le");

        facture.ComplexProperty(f => f.Document, d =>
        {
            d.Property(x => x.NomFichier).HasColumnName("document_nom");
            d.Property(x => x.TypeContenu).HasColumnName("document_type");
            d.Property(x => x.CleStockage).HasColumnName("document_cle");
        });

        facture.Ignore(f => f.Alertes);
        facture.Property<List<Alerte>>("_alertes")
            .HasColumnName("alertes")
            .HasColumnType("jsonb")
            .HasConversion(
                alertes => JsonSerializer.Serialize(alertes, Json),
                json => JsonSerializer.Deserialize<List<Alerte>>(json, Json) ?? new List<Alerte>(),
                // Compare le contenu : refaire un contrôle identique ne modifie pas la ligne.
                new ValueComparer<List<Alerte>>(
                    (a, b) => a == b || (a != null && b != null && a.SequenceEqual(b)),
                    alertes => alertes.Aggregate(0, (h, a) => HashCode.Combine(h, a)),
                    alertes => alertes.ToList()));
    }
}
