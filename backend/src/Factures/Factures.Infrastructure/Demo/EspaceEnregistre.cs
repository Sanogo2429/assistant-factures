using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Factures.Infrastructure.Demo;

/// <summary>Espace d'un visiteur. Son identifiant est l'empreinte du jeton, qui n'est jamais enregistré.</summary>
internal sealed class EspaceEnregistre
{
    public Guid Id { get; init; }
    public DateTimeOffset CreeLe { get; init; }
    public int Depots { get; init; }
}

internal sealed class EspaceConfiguration : IEntityTypeConfiguration<EspaceEnregistre>
{
    public void Configure(EntityTypeBuilder<EspaceEnregistre> espace)
    {
        espace.ToTable("espaces_demo");
        espace.HasKey(e => e.Id);
        espace.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
        espace.Property(e => e.CreeLe).HasColumnName("cree_le");
        espace.Property(e => e.Depots).HasColumnName("depots");
        espace.HasIndex(e => e.CreeLe).HasDatabaseName("ix_espaces_demo_cree_le");
    }
}
