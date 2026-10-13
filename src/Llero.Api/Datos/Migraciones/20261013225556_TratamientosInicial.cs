using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class TratamientosInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Medicamentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Dosis = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Color = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: false),
                    Forma = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TipoHorario = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IntervaloHoras = table.Column<int>(type: "integer", nullable: true),
                    DiasDeLaSemana = table.Column<string[]>(type: "text[]", nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFin = table.Column<DateOnly>(type: "date", nullable: true),
                    Stock = table.Column<int>(type: "integer", nullable: false),
                    UmbralReposicion = table.Column<int>(type: "integer", nullable: false),
                    Indicaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medicamentos", x => x.Id);
                    table.CheckConstraint("CK_Medicamentos_Fechas", "\"FechaFin\" IS NULL OR \"FechaFin\" >= \"FechaInicio\"");
                    table.CheckConstraint("CK_Medicamentos_Stock", "\"Stock\" >= 0");
                    table.CheckConstraint("CK_Medicamentos_UmbralReposicion", "\"UmbralReposicion\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Pastilleros",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Diseno = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Modalidad = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pastilleros", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tomas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MedicamentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    FechaHoraProgramada = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaHoraRespuesta = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    VecesQueVolvioASonar = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tomas", x => x.Id);
                    table.CheckConstraint("CK_Tomas_VecesQueVolvioASonar", "\"VecesQueVolvioASonar\" >= 0");
                    table.ForeignKey(
                        name: "FK_Tomas_Medicamentos_MedicamentoId",
                        column: x => x.MedicamentoId,
                        principalTable: "Medicamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Momentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PastilleroId = table.Column<Guid>(type: "uuid", nullable: false),
                    Identificador = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    HoraConfigurada = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Momentos", x => x.Id);
                    table.UniqueConstraint("AK_Momentos_PastilleroId_Id", x => new { x.PastilleroId, x.Id });
                    table.ForeignKey(
                        name: "FK_Momentos_Pastilleros_PastilleroId",
                        column: x => x.PastilleroId,
                        principalTable: "Pastilleros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Casilleros",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PastilleroId = table.Column<Guid>(type: "uuid", nullable: false),
                    MomentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Dia = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Casilleros", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Casilleros_Momentos_PastilleroId_MomentoId",
                        columns: x => new { x.PastilleroId, x.MomentoId },
                        principalTable: "Momentos",
                        principalColumns: new[] { "PastilleroId", "Id" });
                    table.ForeignKey(
                        name: "FK_Casilleros_Pastilleros_PastilleroId",
                        column: x => x.PastilleroId,
                        principalTable: "Pastilleros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CasilleroMedicamentos",
                columns: table => new
                {
                    CasilleroId = table.Column<Guid>(type: "uuid", nullable: false),
                    MedicamentoId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CasilleroMedicamentos", x => new { x.CasilleroId, x.MedicamentoId });
                    table.ForeignKey(
                        name: "FK_CasilleroMedicamentos_Casilleros_CasilleroId",
                        column: x => x.CasilleroId,
                        principalTable: "Casilleros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CasilleroMedicamentos_Medicamentos_MedicamentoId",
                        column: x => x.MedicamentoId,
                        principalTable: "Medicamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CasilleroMedicamentos_MedicamentoId",
                table: "CasilleroMedicamentos",
                column: "MedicamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Casilleros_PastilleroId_MomentoId",
                table: "Casilleros",
                columns: new[] { "PastilleroId", "MomentoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Momentos_PastilleroId_Identificador",
                table: "Momentos",
                columns: new[] { "PastilleroId", "Identificador" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tomas_MedicamentoId_FechaHoraProgramada",
                table: "Tomas",
                columns: new[] { "MedicamentoId", "FechaHoraProgramada" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CasilleroMedicamentos");

            migrationBuilder.DropTable(
                name: "Tomas");

            migrationBuilder.DropTable(
                name: "Casilleros");

            migrationBuilder.DropTable(
                name: "Medicamentos");

            migrationBuilder.DropTable(
                name: "Momentos");

            migrationBuilder.DropTable(
                name: "Pastilleros");
        }
    }
}
