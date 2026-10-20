using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class PlantillasPastilleros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlantillasPastilleros",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PerfilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Diseno = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Modalidad = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlantillasPastilleros", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlantillasPastilleros_Perfiles_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ColocacionesPlantilla",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Dia = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Parte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MedicamentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlantillaId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ColocacionesPlantilla", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ColocacionesPlantilla_PlantillasPastilleros_PlantillaId",
                        column: x => x.PlantillaId,
                        principalTable: "PlantillasPastilleros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MomentosPlantilla",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Parte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Hora = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    PlantillaId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MomentosPlantilla", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MomentosPlantilla_PlantillasPastilleros_PlantillaId",
                        column: x => x.PlantillaId,
                        principalTable: "PlantillasPastilleros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ColocacionesPlantilla_PlantillaId",
                table: "ColocacionesPlantilla",
                column: "PlantillaId");

            migrationBuilder.CreateIndex(
                name: "IX_MomentosPlantilla_PlantillaId",
                table: "MomentosPlantilla",
                column: "PlantillaId");

            migrationBuilder.CreateIndex(
                name: "IX_PlantillasPastilleros_PerfilId",
                table: "PlantillasPastilleros",
                column: "PerfilId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ColocacionesPlantilla");

            migrationBuilder.DropTable(
                name: "MomentosPlantilla");

            migrationBuilder.DropTable(
                name: "PlantillasPastilleros");
        }
    }
}
