using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Factures.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Initiale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bons_commande",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cle_numero = table.Column<string>(type: "text", nullable: false),
                    fournisseur = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    montant_ht = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bons_commande", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "factures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    deposee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motif = table.Column<string>(type: "text", nullable: true),
                    decidee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cle_fournisseur = table.Column<string>(type: "text", nullable: true),
                    cle_numero = table.Column<string>(type: "text", nullable: true),
                    alertes = table.Column<string>(type: "jsonb", nullable: false),
                    document_cle = table.Column<string>(type: "text", nullable: false),
                    document_nom = table.Column<string>(type: "text", nullable: false),
                    document_type = table.Column<string>(type: "text", nullable: false),
                    date_facture = table.Column<DateOnly>(type: "date", nullable: true),
                    fournisseur = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    montant_ht = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    montant_ttc = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    montant_tva = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    numero = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    numero_bon_commande = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_factures", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_bons_commande_numero",
                table: "bons_commande",
                column: "cle_numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_factures_fournisseur_numero",
                table: "factures",
                columns: new[] { "cle_fournisseur", "cle_numero" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bons_commande");

            migrationBuilder.DropTable(
                name: "factures");
        }
    }
}
