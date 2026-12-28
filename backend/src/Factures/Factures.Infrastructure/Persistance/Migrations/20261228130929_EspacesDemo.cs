using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Factures.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class EspacesDemo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_factures_document_sha256",
                table: "factures");

            migrationBuilder.DropIndex(
                name: "ix_factures_fournisseur_numero",
                table: "factures");

            migrationBuilder.DropIndex(
                name: "ux_bons_commande_numero",
                table: "bons_commande");

            migrationBuilder.AddColumn<Guid>(
                name: "espace_id",
                table: "factures",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "espace_id",
                table: "bons_commande",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "espaces_demo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cree_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    depots = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_espaces_demo", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_factures_document_sha256",
                table: "factures",
                columns: new[] { "espace_id", "document_sha256" });

            migrationBuilder.CreateIndex(
                name: "ix_factures_fournisseur_numero",
                table: "factures",
                columns: new[] { "espace_id", "cle_fournisseur", "cle_numero" });

            migrationBuilder.CreateIndex(
                name: "ux_bons_commande_numero",
                table: "bons_commande",
                columns: new[] { "espace_id", "cle_numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_espaces_demo_cree_le",
                table: "espaces_demo",
                column: "cree_le");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "espaces_demo");

            migrationBuilder.DropIndex(
                name: "ix_factures_document_sha256",
                table: "factures");

            migrationBuilder.DropIndex(
                name: "ix_factures_fournisseur_numero",
                table: "factures");

            migrationBuilder.DropIndex(
                name: "ux_bons_commande_numero",
                table: "bons_commande");

            migrationBuilder.DropColumn(
                name: "espace_id",
                table: "factures");

            migrationBuilder.DropColumn(
                name: "espace_id",
                table: "bons_commande");

            migrationBuilder.CreateIndex(
                name: "ix_factures_document_sha256",
                table: "factures",
                column: "document_sha256");

            migrationBuilder.CreateIndex(
                name: "ix_factures_fournisseur_numero",
                table: "factures",
                columns: new[] { "cle_fournisseur", "cle_numero" });

            migrationBuilder.CreateIndex(
                name: "ux_bons_commande_numero",
                table: "bons_commande",
                column: "cle_numero",
                unique: true);
        }
    }
}
