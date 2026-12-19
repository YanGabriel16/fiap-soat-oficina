using Oficina.Domain.Common;
using Oficina.Domain.Dtos;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;
using Oficina.Domain.Interfaces.Services;
using Oficina.Application.Abstractions;

namespace Oficina.Application.Services;

public sealed class OrcamentoService(IOrcamentoRepository repository, IOrdemServicoRepository ordemRepository, IClienteRepository clienteRepository, IItemCatalogoRepository itemRepository, IUnitOfWork unitOfWork) : IOrcamentoService
{
    public async Task<OrcamentoDto?> ObterPorOrdemAsync(Guid ordemServicoId, Guid? usuarioId, bool cliente, CancellationToken ct)
    {
        var orcamento = await repository.ObterPorOrdemAsync(ordemServicoId, ct);
        if (orcamento is null) return null;
        if (cliente && (!usuarioId.HasValue || (await clienteRepository.ObterPorUsuarioAsync(usuarioId.Value, ct))?.Id != orcamento.ClienteId)) 
            throw new ConflitoException("O cliente não pode acessar este orçamento.");
        return Map(orcamento);
    }

    public Task DecidirExternamenteAsync(Guid ordemServicoId, StatusOrcamento decisao, CancellationToken ct)
        => AplicarDecisaoAsync(ordemServicoId, decisao, Guid.Empty, $"Decisão externa: orçamento {decisao}.", ct);

    public async Task DecidirAsync(Guid ordemServicoId, Guid usuarioId, StatusOrcamento decisao, CancellationToken ct)
    {
        var cliente = await clienteRepository.ObterPorUsuarioAsync(usuarioId, ct)
            ?? throw new ConflitoException("Usuário não possui cadastro de cliente.");
        var orcamento = await repository.ObterPorOrdemAsync(ordemServicoId, ct)
            ?? throw new OrcamentoNaoEncontradoException();

        if (orcamento.ClienteId != cliente.Id)
            throw new ConflitoException("O orçamento não pertence ao cliente autenticado.");

        await AplicarDecisaoAsync(ordemServicoId, decisao, usuarioId, $"Orçamento {decisao}.", ct);
    }

    private async Task AplicarDecisaoAsync(Guid ordemServicoId, StatusOrcamento decisao, Guid usuarioId, string observacao, CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
        var orcamento = await repository.ObterPorOrdemAsync(ordemServicoId, ct) ?? throw new OrcamentoNaoEncontradoException();
        orcamento.Decidir(decisao);

        foreach (var item in orcamento.Itens)
        {
            var itemCatalogo = await itemRepository.ObterPorIdAsync(item.ItemCatalogoId, ct)
                ?? throw new KeyNotFoundException("Item de catálogo não encontrado para movimentação de estoque.");

            if (decisao == StatusOrcamento.Aprovado)
            {
                itemCatalogo.ReservarEstoque(item.Quantidade);
                await unitOfWork.AddAsync(new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.EstoqueReservado), ct);
            }
            else if (itemCatalogo.QuantidadeReservada >= item.Quantidade)
            {
                itemCatalogo.LiberarReserva(item.Quantidade);
                await unitOfWork.AddAsync(new HistoricoItemCatalogo(itemCatalogo, AcaoHistoricoItemCatalogo.ReservaCancelada), ct);
            }
        }

        var ordem = await ordemRepository.ObterPorIdAsync(ordemServicoId, ct) ?? throw new OrdemNaoEncontradaException();
        var novoStatus = decisao == StatusOrcamento.Aprovado ? StatusOrdemServico.EmExecucao : StatusOrdemServico.Recebida;
        if (ordem.Status == StatusOrdemServico.AguardandoAprovacao) ordem.AlterarStatus(novoStatus);
        await unitOfWork.AddAsync(new HistoricoOrdemServico(ordem.Id, StatusOrdemServico.AguardandoAprovacao, novoStatus, observacao, usuarioId, TipoHistoricoOrdem.Orcamento), ct);

        await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    private static OrcamentoDto Map(Orcamento x) 
        => new(x.Id, x.OrdemServicoId, x.ClienteId, x.ValorMaoDeObra, x.ValorTotal, x.Status, x.DataCriacao, x.DataDecisao, x.PrazoEstimadoChegada, x.ObservacaoPrazo, x.PrazoInformadoEm, x.Itens.Select(i => new OrcamentoItemDto(i.ItemCatalogoId, i.ItemCatalogo?.Nome ?? string.Empty, i.Quantidade, i.ValorUnitario, i.ValorTotal)).ToList());
}
