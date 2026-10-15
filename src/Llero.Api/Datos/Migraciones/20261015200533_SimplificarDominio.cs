using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class SimplificarDominio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TipoHorario",
                table: "Medicamentos");

            migrationBuilder.RenameColumn(
                name: "Identificador",
                table: "Momentos",
                newName: "Parte");

            migrationBuilder.RenameIndex(
                name: "IX_Momentos_PastilleroId_Identificador",
                table: "Momentos",
                newName: "IX_Momentos_PastilleroId_Parte");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Parte",
                table: "Momentos",
                newName: "Identificador");

            migrationBuilder.RenameIndex(
                name: "IX_Momentos_PastilleroId_Parte",
                table: "Momentos",
                newName: "IX_Momentos_PastilleroId_Identificador");

            migrationBuilder.AddColumn<string>(
                name: "TipoHorario",
                table: "Medicamentos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            // Se reconstruye el tipo de horario a partir del intervalo, que guarda la misma información.
            migrationBuilder.Sql(
                "UPDATE \"Medicamentos\" SET \"TipoHorario\" = CASE WHEN \"IntervaloHoras\" IS NULL THEN 'HoraFija' ELSE 'CadaXHoras' END;");
        }
    }
}
