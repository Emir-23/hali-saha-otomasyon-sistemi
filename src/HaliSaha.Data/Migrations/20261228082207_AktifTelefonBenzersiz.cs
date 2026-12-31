using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HaliSaha.Data.Migrations
{
    /// <inheritdoc />
    public partial class AktifTelefonBenzersiz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // MariaDB, AddColumn'un ürettiği "STORED NULL" yazımını kabul etmez; bu SQL ikisinde de geçerlidir.
            migrationBuilder.Sql(
                "ALTER TABLE `Musteriler` ADD COLUMN `AktifTelefon` varchar(20) CHARACTER SET utf8mb4 " +
                "GENERATED ALWAYS AS (CASE WHEN `Aktif` THEN RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(`Telefon`, ' ', ''), '-', ''), '(', ''), ')', ''), 10) END) STORED;");

            migrationBuilder.CreateIndex(
                name: "IX_Musteriler_AktifTelefon",
                table: "Musteriler",
                column: "AktifTelefon",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Musteriler_AktifTelefon",
                table: "Musteriler");

            migrationBuilder.DropColumn(
                name: "AktifTelefon",
                table: "Musteriler");
        }
    }
}
