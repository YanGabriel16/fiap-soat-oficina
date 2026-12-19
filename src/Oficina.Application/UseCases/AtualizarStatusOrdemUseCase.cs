using Oficina.Application.Abstractions;
using Oficina.Domain.Common;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.UseCases;

public interface IAtualizarStatusOrdemUseCase : IUseCase
{
    Task ExecutarAsync(Guid ordemId, StatusOrdemServico novoStatus, Guid usuarioId, string? observacao, CancellationToken ct);
}

public sealed class AtualizarStatusOrdemUseCase(
    IOrdemServicoRepository ordemRepository,
    IItemCatalogoRepository itemRepository,
    IUnitOfWork unitOfWork) : IAtualizarStatusOrdemUseCase
{
    public async Task ExecutarAsync(Guid ordemId, StatusOrdemServico novoStatus, Guid usuarioId, string? observacao, CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var ordem = await ordemRepository.ObterDetalhadaAsync(ordemId, ct)
                ?? throw new OrdemNaoEncontradaException();
            var anterior = ordem.Status;

            ordem.AlterarStatus(novoStatus);

            if (novoStatus == StatusOrdemServico.Finalizada)
            {
                foreach (var item in ordem.Itens)
                {
                    var itemCatalogo = await itemRepository.ObterPorIdAsync(item.ItemCatalogoId, ct)
                        ?? throw new KeyNotFoundException("Item de catálogo não encontrado para baixa de estoque.");

                    if (itemCatalogo.QuantidadeReservada >= item.Quantidade)
                    {
                        itemCatalogo.ConfirmarReserva(item.Quantidade);
                        await unitOfWork.AddAsync(
                            new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.ReservaConfirmada), ct);
                    }
                }
            }

            await unitOfWork.AddAsync(
                new HistoricoOrdemServico(
                    ordemId,
                    anterior,
                    novoStatus,
                    observacao,
                    usuarioId), ct);

            await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
