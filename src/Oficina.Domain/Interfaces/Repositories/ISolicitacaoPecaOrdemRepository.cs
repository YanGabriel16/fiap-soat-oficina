using Oficina.Domain.Entities;

namespace Oficina.Domain.Interfaces.Repositories;

public interface ISolicitacaoPecaOrdemRepository
{
    Task<IReadOnlyList<SolicitacaoPecaOrdem>> ListarPendentesPorItemAsync(Guid itemCatalogoId, CancellationToken ct);
    Task<IReadOnlyList<SolicitacaoPecaOrdem>> ListarPendentesPorOrdemAsync(Guid ordemServicoId, CancellationToken ct);
}
