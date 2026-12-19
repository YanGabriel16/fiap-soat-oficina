using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oficina.Infra.Data.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class FluxoPecasAprovacaoEspera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ObservacaoPrazo",
                schema: "oficina",
                table: "orcamentos",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PrazoEstimadoChegada",
                schema: "oficina",
                table: "orcamentos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PrazoInformadoEm",
                schema: "oficina",
                table: "orcamentos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "solicitacoes_pecas_ordens",
                schema: "oficina",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrdemServicoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemCatalogoId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantidadeNecessaria = table.Column<int>(type: "integer", nullable: false),
                    QuantidadeRecebida = table.Column<int>(type: "integer", nullable: false),
                    PrazoEstimadoChegada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DataCriacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DataUltimaModificacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DataExclusao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solicitacoes_pecas_ordens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_solicitacoes_pecas_ordens_itens_catalogo_ItemCatalogoId",
                        column: x => x.ItemCatalogoId,
                        principalSchema: "oficina",
                        principalTable: "itens_catalogo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_solicitacoes_pecas_ordens_ordens_servico_OrdemServicoId",
                        column: x => x.OrdemServicoId,
                        principalSchema: "oficina",
                        principalTable: "ordens_servico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_pecas_ordens_ItemCatalogoId_Status",
                schema: "oficina",
                table: "solicitacoes_pecas_ordens",
                columns: new[] { "ItemCatalogoId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_pecas_ordens_OrdemServicoId_Status",
                schema: "oficina",
                table: "solicitacoes_pecas_ordens",
                columns: new[] { "OrdemServicoId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "solicitacoes_pecas_ordens",
                schema: "oficina");

            migrationBuilder.DropColumn(
                name: "ObservacaoPrazo",
                schema: "oficina",
                table: "orcamentos");

            migrationBuilder.DropColumn(
                name: "PrazoEstimadoChegada",
                schema: "oficina",
                table: "orcamentos");

            migrationBuilder.DropColumn(
                name: "PrazoInformadoEm",
                schema: "oficina",
                table: "orcamentos");
        }
    }
}
