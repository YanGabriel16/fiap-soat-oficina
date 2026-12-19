using Oficina.Application.Abstractions;
using Oficina.Domain.Common;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.UseCases;

public interface IDecidirOrcamentoUseCase : IUseCase
{
    Task ExecutarAsync(Guid ordemId, Guid usuarioId, StatusOrcamento decisao, bool aceitaEspera, CancellationToken ct);
    Task ExecutarNotificacaoExternaAsync(Guid ordemId, StatusOrcamento decisao, bool aceitaEspera, CancellationToken ct);
}

public sealed class DecidirOrcamentoUseCase(
    IOrcamentoRepository orcamentoRepository,
    IOrdemServicoRepository ordemRepository,
    IClienteRepository clienteRepository,
    IItemCatalogoRepository itemRepository,
    IUnitOfWork unitOfWork) : IDecidirOrcamentoUseCase
{
    public async Task ExecutarAsync(Guid ordemId, Guid usuarioId, StatusOrcamento decisao, bool aceitaEspera, CancellationToken ct)
    {
        var cliente = await clienteRepository.ObterPorUsuarioAsync(usuarioId, ct)
            ?? throw new ConflitoException("Usuário não possui cadastro de cliente.");
        var orcamento = await orcamentoRepository.ObterPorOrdemAsync(ordemId, ct)
            ?? throw new OrcamentoNaoEncontradoException();

        if (orcamento.ClienteId != cliente.Id)
            throw new ConflitoException("O orçamento não pertence ao cliente autenticado.");

        await AplicarDecisaoAsync(ordemId, decisao, aceitaEspera, usuarioId, $"Orçamento {decisao}.", ct);
    }

    public Task ExecutarNotificacaoExternaAsync(Guid ordemId, StatusOrcamento decisao, bool aceitaEspera, CancellationToken ct)
        => AplicarDecisaoAsync(ordemId, decisao, aceitaEspera, Guid.Empty, $"Decisão externa: orçamento {decisao}.", ct);

    private async Task AplicarDecisaoAsync(Guid ordemId, StatusOrcamento decisao, bool aceitaEspera, Guid usuarioId, string observacao, CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var orcamento = await orcamentoRepository.ObterPorOrdemAsync(ordemId, ct)
                ?? throw new OrcamentoNaoEncontradoException();
            if (decisao == StatusOrcamento.Aprovado && !aceitaEspera)
            {
                foreach (var item in orcamento.Itens)
                {
                    var itemCatalogo = await itemRepository.ObterPorIdAsync(item.ItemCatalogoId, ct)
                        ?? throw new KeyNotFoundException("Item de catálogo não encontrado.");

                    if (item.Quantidade > itemCatalogo.QuantidadeDisponivel)
                        throw new EstoqueInsuficienteException(
                            $"Estoque insuficiente para {itemCatalogo.Nome}. Disponível: {itemCatalogo.QuantidadeDisponivel}; necessário: {item.Quantidade}.");
                }
            }

            if (decisao == StatusOrcamento.Aprovado && aceitaEspera)
            {
                if (orcamento.PrazoEstimadoChegada is null)
                    throw new ConflitoException("O atendente deve informar o prazo estimado antes da aprovação com espera.");

                orcamento.Decidir(StatusOrcamento.Aprovado);
            }
            else
            {
                orcamento.Decidir(decisao);
            }

            foreach (var item in orcamento.Itens)
            {
                var itemCatalogo = await itemRepository.ObterPorIdAsync(item.ItemCatalogoId, ct)
                    ?? throw new KeyNotFoundException("Item de catálogo não encontrado para movimentação de estoque.");

                if (orcamento.Status is StatusOrcamento.Aprovado or StatusOrcamento.AprovadoComEspera)
                {
                    var quantidadeDisponivel = itemCatalogo.QuantidadeDisponivel;
                    var quantidadeReservar = decisao == StatusOrcamento.Aprovado && aceitaEspera
                        ? Math.Min(item.Quantidade, quantidadeDisponivel)
                        : item.Quantidade;

                    if (quantidadeReservar > 0)
                    {
                        itemCatalogo.ReservarEstoque(quantidadeReservar);
                        await unitOfWork.AddAsync(
                            new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.EstoqueReservado), ct);
                    }

                    var quantidadeFaltante = item.Quantidade - quantidadeReservar;
                    if (quantidadeFaltante > 0)
                    {
                        orcamento.IndicarEspera();
                        await unitOfWork.AddAsync(
                            new SolicitacaoPecaOrdem(
                                ordemId,
                                item.ItemCatalogoId,
                                quantidadeFaltante,
                                orcamento.PrazoEstimadoChegada!.Value), ct);
                    }
                }
                else if (itemCatalogo.QuantidadeReservada >= item.Quantidade)
                {
                    itemCatalogo.LiberarReserva(item.Quantidade);
                    await unitOfWork.AddAsync(
                        new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.ReservaCancelada), ct);
                }
            }

            var ordem = await ordemRepository.ObterPorIdAsync(ordemId, ct)
                ?? throw new OrdemNaoEncontradaException();
            var novoStatus = orcamento.Status switch
            {
                StatusOrcamento.AprovadoComEspera => StatusOrdemServico.AguardandoPecas,
                StatusOrcamento.Aprovado => StatusOrdemServico.EmExecucao,
                _ => StatusOrdemServico.Recebida
            };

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
