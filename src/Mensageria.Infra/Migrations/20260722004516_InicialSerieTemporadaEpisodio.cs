using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mensageria.Infra.Migrations
{
    /// <inheritdoc />
    public partial class InicialSerieTemporadaEpisodio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Series",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NotaMedia = table.Column<decimal>(type: "decimal(4,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Series", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Temporadas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SerieId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    NotaMedia = table.Column<decimal>(type: "decimal(4,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Temporadas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Temporadas_Series_SerieId",
                        column: x => x.SerieId,
                        principalTable: "Series",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Episodios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemporadaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Episodios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Episodios_Temporadas_TemporadaId",
                        column: x => x.TemporadaId,
                        principalTable: "Temporadas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Avaliacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EpisodioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nota = table.Column<int>(type: "int", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Avaliacoes", x => x.Id);
                    table.CheckConstraint("CK_Avaliacoes_Nota", "[Nota] BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_Avaliacoes_Episodios_EpisodioId",
                        column: x => x.EpisodioId,
                        principalTable: "Episodios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Series",
                columns: new[] { "Id", "NotaMedia", "Titulo" },
                values: new object[] { new Guid("10000000-0000-0000-0000-000000000001"), 8.00m, "Serie Piloto" });

            migrationBuilder.InsertData(
                table: "Temporadas",
                columns: new[] { "Id", "NotaMedia", "Numero", "SerieId" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), 8.00m, 1, new Guid("10000000-0000-0000-0000-000000000001") },
                    { new Guid("20000000-0000-0000-0000-000000000002"), 8.00m, 2, new Guid("10000000-0000-0000-0000-000000000001") }
                });

            migrationBuilder.InsertData(
                table: "Episodios",
                columns: new[] { "Id", "Numero", "TemporadaId", "Titulo" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), 1, new Guid("20000000-0000-0000-0000-000000000001"), "O Comeco" },
                    { new Guid("30000000-0000-0000-0000-000000000002"), 2, new Guid("20000000-0000-0000-0000-000000000001"), "A Virada" },
                    { new Guid("30000000-0000-0000-0000-000000000003"), 3, new Guid("20000000-0000-0000-0000-000000000001"), "O Fecho da Temporada" },
                    { new Guid("30000000-0000-0000-0000-000000000004"), 1, new Guid("20000000-0000-0000-0000-000000000002"), "Novos Rumos" },
                    { new Guid("30000000-0000-0000-0000-000000000005"), 2, new Guid("20000000-0000-0000-0000-000000000002"), "O Final" }
                });

            migrationBuilder.InsertData(
                table: "Avaliacoes",
                columns: new[] { "Id", "CriadoEm", "EpisodioId", "Nota" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("30000000-0000-0000-0000-000000000001"), 8 },
                    { new Guid("40000000-0000-0000-0000-000000000002"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("30000000-0000-0000-0000-000000000002"), 9 },
                    { new Guid("40000000-0000-0000-0000-000000000003"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("30000000-0000-0000-0000-000000000003"), 7 },
                    { new Guid("40000000-0000-0000-0000-000000000004"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("30000000-0000-0000-0000-000000000004"), 10 },
                    { new Guid("40000000-0000-0000-0000-000000000005"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("30000000-0000-0000-0000-000000000005"), 6 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Avaliacoes_EpisodioId",
                table: "Avaliacoes",
                column: "EpisodioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Episodios_TemporadaId_Numero",
                table: "Episodios",
                columns: new[] { "TemporadaId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Temporadas_SerieId_Numero",
                table: "Temporadas",
                columns: new[] { "SerieId", "Numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Avaliacoes");

            migrationBuilder.DropTable(
                name: "Episodios");

            migrationBuilder.DropTable(
                name: "Temporadas");

            migrationBuilder.DropTable(
                name: "Series");
        }
    }
}
