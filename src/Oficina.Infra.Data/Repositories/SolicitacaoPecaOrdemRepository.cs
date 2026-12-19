using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;
using Oficina.Infra.Data.Context;

namespace Oficina.Infra.Data.Repositories;

public sealed class SolicitacaoPecaOrdemRepository(OficinaDbContext db) : ISolicitacaoPecaOrdemRepository
{
    public async Task<IReadOnlyList<SolicitacaoPecaOrdem>> ListarPendentesPorItemAsync(Guid itemCatalogoId, CancellationToken ct)
        => await db.SolicitacoesPecasOrdens
            .Where(x => x.ItemCatalogoId == itemCatalogoId
                && x.Status != StatusSolicitacaoPeca.Atendida
                && x.Status != StatusSolicitacaoPeca.Cancelada)
            .OrderBy(x => x.PrazoEstimadoChegada)
            .ThenBy(x => x.DataCriacao)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SolicitacaoPecaOrdem>> ListarPendentesPorOrdemAsync(Guid ordemServicoId, CancellationToken ct)
        => await db.SolicitacoesPecasOrdens
            .Where(x => x.OrdemServicoId == ordemServicoId
                && x.Status != StatusSolicitacaoPeca.Atendida
                && x.Status != StatusSolicitacaoPeca.Cancelada)
            .ToListAsync(ct);
}
