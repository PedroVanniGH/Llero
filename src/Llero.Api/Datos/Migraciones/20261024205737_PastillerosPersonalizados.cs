using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class PastillerosPersonalizados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ColumnasPersonalizadas",
                table: "PlantillasPastilleros",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FilasPersonalizadas",
                table: "PlantillasPastilleros",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Forma",
                table: "PlantillasPastilleros",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Rectangular");

            migrationBuilder.AddColumn<string>(
                name: "TipoDistribucion",
                table: "PlantillasPastilleros",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Generada");

            migrationBuilder.AddColumn<int>(
                name: "ColumnasPersonalizadas",
                table: "Pastilleros",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FilasPersonalizadas",
                table: "Pastilleros",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Forma",
                table: "Pastilleros",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Rectangular");

            migrationBuilder.AddColumn<string>(
                name: "TipoDistribucion",
                table: "Pastilleros",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Generada");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ColumnasPersonalizadas",
                table: "PlantillasPastilleros");

            migrationBuilder.DropColumn(
                name: "FilasPersonalizadas",
                table: "PlantillasPastilleros");

            migrationBuilder.DropColumn(
                name: "Forma",
                table: "PlantillasPastilleros");

            migrationBuilder.DropColumn(
                name: "TipoDistribucion",
                table: "PlantillasPastilleros");

            migrationBuilder.DropColumn(
                name: "ColumnasPersonalizadas",
                table: "Pastilleros");

            migrationBuilder.DropColumn(
                name: "FilasPersonalizadas",
                table: "Pastilleros");

            migrationBuilder.DropColumn(
                name: "Forma",
                table: "Pastilleros");

            migrationBuilder.DropColumn(
                name: "TipoDistribucion",
                table: "Pastilleros");
        }
    }
}
