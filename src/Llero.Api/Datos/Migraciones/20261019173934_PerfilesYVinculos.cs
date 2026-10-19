using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Llero.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class PerfilesYVinculos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PerfilId",
                table: "Pastilleros",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "PerfilId",
                table: "Medicamentos",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "Perfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TitularUsuarioId = table.Column<string>(type: "text", nullable: false),
                    EsACargo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Perfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Perfiles_AspNetUsers_TitularUsuarioId",
                        column: x => x.TitularUsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CodigosInvitacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PerfilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Texto = table.Column<string>(type: "character(8)", fixedLength: true, maxLength: 8, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaHoraCreacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaHoraUso = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigosInvitacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigosInvitacion_Perfiles_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vinculos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PerfilId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<string>(type: "text", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaHoraCreacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vinculos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vinculos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Vinculos_Perfiles_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a01", "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a01", "Paciente", "PACIENTE" },
                    { "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a02", "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a02", "Cuidador", "CUIDADOR" },
                    { "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a03", "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a03", "Profesional", "PROFESIONAL" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pastilleros_PerfilId",
                table: "Pastilleros",
                column: "PerfilId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Medicamentos_PerfilId",
                table: "Medicamentos",
                column: "PerfilId");

            migrationBuilder.CreateIndex(
                name: "IX_CodigosInvitacion_PerfilId",
                table: "CodigosInvitacion",
                column: "PerfilId");

            migrationBuilder.CreateIndex(
                name: "IX_CodigosInvitacion_Texto",
                table: "CodigosInvitacion",
                column: "Texto",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Perfiles_PerfilPropioUnico",
                table: "Perfiles",
                column: "TitularUsuarioId",
                unique: true,
                filter: "\"EsACargo\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Perfiles_TitularUsuarioId",
                table: "Perfiles",
                column: "TitularUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Vinculos_PerfilId_UsuarioId",
                table: "Vinculos",
                columns: new[] { "PerfilId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vinculos_UsuarioId",
                table: "Vinculos",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Medicamentos_Perfiles_PerfilId",
                table: "Medicamentos",
                column: "PerfilId",
                principalTable: "Perfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pastilleros_Perfiles_PerfilId",
                table: "Pastilleros",
                column: "PerfilId",
                principalTable: "Perfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Datos (agregado a mano): las cuentas que ya existían pasan a tener su perfil propio,
            // con el nombre que tenían, y el rol Paciente. Va ANTES de borrar NombreCompleto para no perder los nombres.
            migrationBuilder.Sql("""
                INSERT INTO "Perfiles" ("Id", "Nombre", "TitularUsuarioId", "EsACargo")
                SELECT gen_random_uuid(), COALESCE(NULLIF(TRIM(u."NombreCompleto"), ''), u."Email", 'Sin nombre'), u."Id", false
                FROM "AspNetUsers" u;
                """);

            migrationBuilder.Sql("""
                INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
                SELECT u."Id", '5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a01'
                FROM "AspNetUsers" u
                WHERE NOT EXISTS (
                    SELECT 1 FROM "AspNetUserRoles" r
                    WHERE r."UserId" = u."Id" AND r."RoleId" = '5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a01');
                """);

            // El nombre ahora vive solo en el perfil propio.
            migrationBuilder.DropColumn(
                name: "NombreCompleto",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Al revertir, se recupera el nombre desde el perfil propio antes de borrar la tabla Perfiles.
            migrationBuilder.AddColumn<string>(
                name: "NombreCompleto",
                table: "AspNetUsers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "AspNetUsers" u
                SET "NombreCompleto" = LEFT(p."Nombre", 200)
                FROM "Perfiles" p
                WHERE p."TitularUsuarioId" = u."Id" AND p."EsACargo" = false;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Medicamentos_Perfiles_PerfilId",
                table: "Medicamentos");

            migrationBuilder.DropForeignKey(
                name: "FK_Pastilleros_Perfiles_PerfilId",
                table: "Pastilleros");

            migrationBuilder.DropTable(
                name: "CodigosInvitacion");

            migrationBuilder.DropTable(
                name: "Vinculos");

            migrationBuilder.DropTable(
                name: "Perfiles");

            migrationBuilder.DropIndex(
                name: "IX_Pastilleros_PerfilId",
                table: "Pastilleros");

            migrationBuilder.DropIndex(
                name: "IX_Medicamentos_PerfilId",
                table: "Medicamentos");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a01");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a02");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a03");

            migrationBuilder.DropColumn(
                name: "PerfilId",
                table: "Pastilleros");

            migrationBuilder.DropColumn(
                name: "PerfilId",
                table: "Medicamentos");

        }
    }
}
