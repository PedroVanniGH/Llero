using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class RecetasProfesional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecetaId",
                table: "Medicamentos",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Recetas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PerfilId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfesionalUsuarioId = table.Column<string>(type: "text", nullable: false),
                    FechaHoraEmision = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Observaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    FechaHoraAplicacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FechaHoraAnulacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recetas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recetas_AspNetUsers_ProfesionalUsuarioId",
                        column: x => x.ProfesionalUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Recetas_Perfiles_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IndicacionesDeReceta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    NombreMedicamento = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Dosis = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Partes = table.Column<string[]>(type: "text[]", nullable: false),
                    IntervaloHoras = table.Column<int>(type: "integer", nullable: true),
                    TomasPorJornada = table.Column<int>(type: "integer", nullable: true),
                    Dias = table.Column<string[]>(type: "text[]", nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFin = table.Column<DateOnly>(type: "date", nullable: true),
                    Indicaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RecetaId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndicacionesDeReceta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IndicacionesDeReceta_Recetas_RecetaId",
                        column: x => x.RecetaId,
                        principalTable: "Recetas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Medicamentos_RecetaId",
                table: "Medicamentos",
                column: "RecetaId");

            migrationBuilder.CreateIndex(
                name: "IX_IndicacionesDeReceta_RecetaId",
                table: "IndicacionesDeReceta",
                column: "RecetaId");

            migrationBuilder.CreateIndex(
                name: "IX_Recetas_PerfilId",
                table: "Recetas",
                column: "PerfilId");

            migrationBuilder.CreateIndex(
                name: "IX_Recetas_ProfesionalUsuarioId",
                table: "Recetas",
                column: "ProfesionalUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Medicamentos_Recetas_RecetaId",
                table: "Medicamentos",
                column: "RecetaId",
                principalTable: "Recetas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Medicamentos_Recetas_RecetaId",
                table: "Medicamentos");

            migrationBuilder.DropTable(
                name: "IndicacionesDeReceta");

            migrationBuilder.DropTable(
                name: "Recetas");

            migrationBuilder.DropIndex(
                name: "IX_Medicamentos_RecetaId",
                table: "Medicamentos");

            migrationBuilder.DropColumn(
                name: "RecetaId",
                table: "Medicamentos");
        }
    }
}
