using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HaliSaha.Data.Migrations
{
    /// <inheritdoc />
    public partial class OtomatikFiyat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "YogunSaatZammi",
                table: "Isletmeler",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            // "Maç oynandı" işareti kalktı; saati geçen maç kendiliğinden oynanmış sayılır.
            migrationBuilder.Sql("UPDATE `Rezervasyonlar` SET `Durum` = 1 WHERE `Durum` = 3;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "YogunSaatZammi",
                table: "Isletmeler");
        }
    }
}
