using Oficina.Application.Abstractions;
using Oficina.Domain.Common;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.UseCases;

public interface IRegistrarEntradaEstoqueUseCase : IUseCase
{
    Task<Guid> ExecutarAsync(Guid itemCatalogoId, int quantidade, CancellationToken ct);
}

public sealed class RegistrarEntradaEstoqueUseCase(
    IItemCatalogoRepository itemRepository,
    IOrdemServicoRepository ordemRepository,
    ISolicitacaoPecaOrdemRepository solicitacaoRepository,
    IUnitOfWork unitOfWork) : IRegistrarEntradaEstoqueUseCase
{
    public async Task<Guid> ExecutarAsync(Guid itemCatalogoId, int quantidade, CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var item = await itemRepository.ObterPorIdAsync(itemCatalogoId, ct)
                ?? throw new KeyNotFoundException("Item de catálogo não encontrado.");

            item.AdicionarEstoque(quantidade);

            var solicitacoes = await solicitacaoRepository
                .ListarPendentesPorItemAsync(itemCatalogoId, ct);

            var restanteEntrada = quantidade;

            foreach (var solicitacao in solicitacoes)
            {
                if (restanteEntrada <= 0) break;

                var atendida = solicitacao.Receber(restanteEntrada);
                restanteEntrada -= atendida;

                if (atendida > 0)
                {
                    item.ReservarEstoque(atendida);
                    await unitOfWork.AddAsync(
                        new HistoricoItemCatalogo(item, AcaoHistoricoItemCatalogo.EstoqueAdicionado), ct);
                }

                if (solicitacao.Status == StatusSolicitacaoPeca.Atendida)
                {
                    var ordem = await ordemRepository.ObterDetalhadaAsync(solicitacao.OrdemServicoId, ct);
                    if (ordem is { Status: StatusOrdemServico.AguardandoPecas })
                    {
                        var pendentes = await solicitacaoRepository
                        .ListarPendentesPorOrdemAsync(ordem.Id, ct);

                        if (pendentes.Count == 0)
                        {
                            ordem.AlterarStatus(StatusOrdemServico.EmExecucao);
                            await unitOfWork.AddAsync(
                                new HistoricoOrdemServico(
                                    ordem.Id,
                                    StatusOrdemServico.AguardandoPecas,
                                    StatusOrdemServico.EmExecucao,
                                    "Todas as peças recebidas; ordem pronta para execução.",
                                    Guid.Empty), ct);
                        }
                    }
                }
            }

            await unitOfWork.CommitAsync(ct);
            return item.Id;
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
