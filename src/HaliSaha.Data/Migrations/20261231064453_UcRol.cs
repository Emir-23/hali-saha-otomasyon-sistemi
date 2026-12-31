using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HaliSaha.Data.Migrations
{
    /// <inheritdoc />
    public partial class UcRol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IsletmeId",
                table: "Urunler",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IsletmeId",
                table: "Satislar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IsletmeId",
                table: "Sahalar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IsletmeId",
                table: "Odemeler",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IsletmeId",
                table: "Kullanicilar",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Isletmeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Ad = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Adres = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Telefon = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Aktif = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Isletmeler", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "IsletmeMusterileri",
                columns: table => new
                {
                    IsletmeId = table.Column<int>(type: "int", nullable: false),
                    MusteriId = table.Column<int>(type: "int", nullable: false),
                    Notlar = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsletmeMusterileri", x => new { x.IsletmeId, x.MusteriId });
                    table.ForeignKey(
                        name: "FK_IsletmeMusterileri_Isletmeler_IsletmeId",
                        column: x => x.IsletmeId,
                        principalTable: "Isletmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IsletmeMusterileri_Musteriler_MusteriId",
                        column: x => x.MusteriId,
                        principalTable: "Musteriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            MevcutKayitlariTasi(migrationBuilder);

            migrationBuilder.DropColumn(
                name: "Notlar",
                table: "Musteriler");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_IsletmeId",
                table: "Urunler",
                column: "IsletmeId");

            migrationBuilder.CreateIndex(
                name: "IX_Satislar_IsletmeId",
                table: "Satislar",
                column: "IsletmeId");

            migrationBuilder.CreateIndex(
                name: "IX_Sahalar_IsletmeId",
                table: "Sahalar",
                column: "IsletmeId");

            migrationBuilder.CreateIndex(
                name: "IX_Odemeler_IsletmeId_OdemeTarihi",
                table: "Odemeler",
                columns: new[] { "IsletmeId", "OdemeTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_IsletmeId",
                table: "Kullanicilar",
                column: "IsletmeId");

            migrationBuilder.CreateIndex(
                name: "IX_IsletmeMusterileri_MusteriId",
                table: "IsletmeMusterileri",
                column: "MusteriId");

            migrationBuilder.AddForeignKey(
                name: "FK_Kullanicilar_Isletmeler_IsletmeId",
                table: "Kullanicilar",
                column: "IsletmeId",
                principalTable: "Isletmeler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Odemeler_Isletmeler_IsletmeId",
                table: "Odemeler",
                column: "IsletmeId",
                principalTable: "Isletmeler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Sahalar_Isletmeler_IsletmeId",
                table: "Sahalar",
                column: "IsletmeId",
                principalTable: "Isletmeler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Satislar_Isletmeler_IsletmeId",
                table: "Satislar",
                column: "IsletmeId",
                principalTable: "Isletmeler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Urunler_Isletmeler_IsletmeId",
                table: "Urunler",
                column: "IsletmeId",
                principalTable: "Isletmeler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <summary>Tek işletmeli dönemden kalan bütün kayıtlar ilk halı sahaya bağlanır; hiçbir kayıt silinmez.</summary>
        private static void MevcutKayitlariTasi(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "INSERT INTO `Isletmeler` (`Ad`, `OlusturmaTarihi`, `Aktif`) " +
                "SELECT 'Merkez Halı Saha Tesisleri', NOW(6), 1 FROM DUAL " +
                "WHERE EXISTS (SELECT 1 FROM `Sahalar`) OR EXISTS (SELECT 1 FROM `Musteriler`) " +
                "OR EXISTS (SELECT 1 FROM `Urunler`) OR EXISTS (SELECT 1 FROM `Odemeler`);");
            foreach (var tablo in new[] { "Sahalar", "Urunler", "Satislar", "Odemeler" })
                migrationBuilder.Sql($"UPDATE `{tablo}` SET `IsletmeId` = (SELECT MIN(`Id`) FROM `Isletmeler`);");
            migrationBuilder.Sql(
                "INSERT INTO `IsletmeMusterileri` (`IsletmeId`, `MusteriId`, `Notlar`) " +
                "SELECT i.`Id`, m.`Id`, m.`Notlar` FROM `Musteriler` m JOIN `Isletmeler` i;");
            // Personel rolü kaldırıldı. Hesap, eski işlemlerde adı kalsın diye silinmez, yalnızca kapatılır.
            migrationBuilder.Sql("UPDATE `Kullanicilar` SET `Aktif` = 0 WHERE `Rol` = 2;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Kullanicilar_Isletmeler_IsletmeId",
                table: "Kullanicilar");

            migrationBuilder.DropForeignKey(
                name: "FK_Odemeler_Isletmeler_IsletmeId",
                table: "Odemeler");

            migrationBuilder.DropForeignKey(
                name: "FK_Sahalar_Isletmeler_IsletmeId",
                table: "Sahalar");

            migrationBuilder.DropForeignKey(
                name: "FK_Satislar_Isletmeler_IsletmeId",
                table: "Satislar");

            migrationBuilder.DropForeignKey(
                name: "FK_Urunler_Isletmeler_IsletmeId",
                table: "Urunler");

            migrationBuilder.AddColumn<string>(
                name: "Notlar",
                table: "Musteriler",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(
                "UPDATE `Musteriler` m JOIN `IsletmeMusterileri` b ON b.`MusteriId` = m.`Id` SET m.`Notlar` = b.`Notlar` WHERE b.`Notlar` IS NOT NULL;");

            migrationBuilder.DropTable(
                name: "IsletmeMusterileri");

            migrationBuilder.DropTable(
                name: "Isletmeler");

            migrationBuilder.DropIndex(
                name: "IX_Urunler_IsletmeId",
                table: "Urunler");

            migrationBuilder.DropIndex(
                name: "IX_Satislar_IsletmeId",
                table: "Satislar");

            migrationBuilder.DropIndex(
                name: "IX_Sahalar_IsletmeId",
                table: "Sahalar");

            migrationBuilder.DropIndex(
                name: "IX_Odemeler_IsletmeId_OdemeTarihi",
                table: "Odemeler");

            migrationBuilder.DropIndex(
                name: "IX_Kullanicilar_IsletmeId",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "IsletmeId",
                table: "Urunler");

            migrationBuilder.DropColumn(
                name: "IsletmeId",
                table: "Satislar");

            migrationBuilder.DropColumn(
                name: "IsletmeId",
                table: "Sahalar");

            migrationBuilder.DropColumn(
                name: "IsletmeId",
                table: "Odemeler");

            migrationBuilder.DropColumn(
                name: "IsletmeId",
                table: "Kullanicilar");
        }
    }
}
