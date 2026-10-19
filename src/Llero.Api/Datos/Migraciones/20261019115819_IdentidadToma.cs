using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class IdentidadToma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tomas_MedicamentoId_FechaHoraProgramada",
                table: "Tomas");

            migrationBuilder.AddColumn<DateOnly>(
                name: "Jornada",
                table: "Tomas",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<int>(
                name: "NumeroDeToma",
                table: "Tomas",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ParteDelDia",
                table: "Tomas",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Tomas_MedicamentoId_Jornada_ParteDelDia_NumeroDeToma",
                table: "Tomas",
                columns: new[] { "MedicamentoId", "Jornada", "ParteDelDia", "NumeroDeToma" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tomas_MedicamentoId_Jornada_ParteDelDia_NumeroDeToma",
                table: "Tomas");

            migrationBuilder.DropColumn(
                name: "Jornada",
                table: "Tomas");

            migrationBuilder.DropColumn(
                name: "NumeroDeToma",
                table: "Tomas");

            migrationBuilder.DropColumn(
                name: "ParteDelDia",
                table: "Tomas");

            migrationBuilder.CreateIndex(
                name: "IX_Tomas_MedicamentoId_FechaHoraProgramada",
                table: "Tomas",
                columns: new[] { "MedicamentoId", "FechaHoraProgramada" });
        }
    }
}
