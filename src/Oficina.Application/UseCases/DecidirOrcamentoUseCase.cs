using Oficina.Application.Abstractions;
using Oficina.Domain.Common;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.UseCases;

public interface IDecidirOrcamentoUseCase : IUseCase
{
    Task ExecutarAsync(Guid ordemId, Guid usuarioId, StatusOrcamento decisao, CancellationToken ct);
    Task ExecutarNotificacaoExternaAsync(Guid ordemId, StatusOrcamento decisao, CancellationToken ct);
}

public sealed class DecidirOrcamentoUseCase(
    IOrcamentoRepository orcamentoRepository,
    IOrdemServicoRepository ordemRepository,
    IClienteRepository clienteRepository,
    IItemCatalogoRepository itemRepository,
    IUnitOfWork unitOfWork) : IDecidirOrcamentoUseCase
{
    public async Task ExecutarAsync(Guid ordemId, Guid usuarioId, StatusOrcamento decisao, CancellationToken ct)
    {
        var cliente = await clienteRepository.ObterPorUsuarioAsync(usuarioId, ct)
            ?? throw new ConflitoException("Usuário não possui cadastro de cliente.");
        var orcamento = await orcamentoRepository.ObterPorOrdemAsync(ordemId, ct)
            ?? throw new OrcamentoNaoEncontradoException();

        if (orcamento.ClienteId != cliente.Id)
            throw new ConflitoException("O orçamento não pertence ao cliente autenticado.");

        await AplicarDecisaoAsync(ordemId, decisao, usuarioId, $"Orçamento {decisao}.", ct);
    }

    public Task ExecutarNotificacaoExternaAsync(Guid ordemId, StatusOrcamento decisao, CancellationToken ct)
        => AplicarDecisaoAsync(ordemId, decisao, Guid.Empty, $"Decisão externa: orçamento {decisao}.", ct);

    private async Task AplicarDecisaoAsync(Guid ordemId, StatusOrcamento decisao, Guid usuarioId, string observacao, CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var orcamento = await orcamentoRepository.ObterPorOrdemAsync(ordemId, ct)
                ?? throw new OrcamentoNaoEncontradoException();
            orcamento.Decidir(decisao);

            foreach (var item in orcamento.Itens)
            {
                var itemCatalogo = await itemRepository.ObterPorIdAsync(item.ItemCatalogoId, ct)
                    ?? throw new KeyNotFoundException("Item de catálogo não encontrado para movimentação de estoque.");

                if (decisao == StatusOrcamento.Aprovado)
                {
                    itemCatalogo.ReservarEstoque(item.Quantidade);
                    await unitOfWork.AddAsync(
                        new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.EstoqueReservado), ct);
                }
                else
                {
                    if (itemCatalogo.QuantidadeReservada >= item.Quantidade)
                    {
                        itemCatalogo.LiberarReserva(item.Quantidade);
                        await unitOfWork.AddAsync(
                            new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.ReservaCancelada), ct);
                    }
                }
            }

            var ordem = await ordemRepository.ObterPorIdAsync(ordemId, ct)
                ?? throw new OrdemNaoEncontradaException();
            var novoStatus = decisao == StatusOrcamento.Aprovado
                ? StatusOrdemServico.EmExecucao
                : StatusOrdemServico.Recebida;

            if (ordem.Status == StatusOrdemServico.AguardandoAprovacao)
                ordem.AlterarStatus(novoStatus);

            await unitOfWork.AddAsync(
                new HistoricoOrdemServico(
                    ordem.Id,
                    StatusOrdemServico.AguardandoAprovacao,
                    novoStatus,
                    observacao,
                    usuarioId,
                    TipoHistoricoOrdem.Orcamento), ct);

            await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
