using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class HoraRealYConfiguracionAlarma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaHoraReal",
                table: "Tomas",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConfiguracionesAlarma",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<string>(type: "text", nullable: false),
                    MinutosQueSuena = table.Column<int>(type: "integer", nullable: false),
                    MinutosParaVolverASonar = table.Column<int>(type: "integer", nullable: false),
                    MinutosDeEsperaAlPosponer = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesAlarma", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConfiguracionesAlarma_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesAlarma_UsuarioId",
                table: "ConfiguracionesAlarma",
                column: "UsuarioId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionesAlarma");

            migrationBuilder.DropColumn(
                name: "FechaHoraReal",
                table: "Tomas");
        }
    }
}
