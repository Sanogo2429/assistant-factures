using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Factures.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class EmpreinteFichier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "document_sha256",
                table: "factures",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_factures_document_sha256",
                table: "factures",
                column: "document_sha256");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_factures_document_sha256",
                table: "factures");

            migrationBuilder.DropColumn(
                name: "document_sha256",
                table: "factures");
        }
    }
}
