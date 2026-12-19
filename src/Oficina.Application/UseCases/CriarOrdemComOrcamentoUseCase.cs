using Oficina.Application.Abstractions;
using Oficina.Domain.Common;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.UseCases;

public interface ICriarOrdemComOrcamentoUseCase : IUseCase
{
    Task<Guid> ExecutarAsync(
        Guid clienteId,
        Guid veiculoId,
        Guid atendenteId,
        string descricao,
        IReadOnlyList<(Guid ItemCatalogoId, int Quantidade)> itens,
        decimal valorMaoDeObra,
        CancellationToken ct);
}

public sealed class CriarOrdemComOrcamentoUseCase(
    IItemCatalogoRepository itemRepository,
    IUnitOfWork unitOfWork) : ICriarOrdemComOrcamentoUseCase
{
    public async Task<Guid> ExecutarAsync(
        Guid clienteId,
        Guid veiculoId,
        Guid atendenteId,
        string descricao,
        IReadOnlyList<(Guid ItemCatalogoId, int Quantidade)> itens,
        decimal valorMaoDeObra,
        CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var ordem = new OrdemServico(clienteId, veiculoId, atendenteId, descricao);
            decimal total = valorMaoDeObra;

            foreach (var item in itens)
            {
                var catalogo = await itemRepository.ObterPorIdAsync(item.ItemCatalogoId, ct)
                    ?? throw new KeyNotFoundException("Item de catálogo não encontrado.");

                if (item.Quantidade > catalogo.QuantidadeEstoque)
                    throw new EstoqueInsuficienteException();

                catalogo.RemoverEstoque(item.Quantidade);
                await unitOfWork.AddAsync(
                    new HistoricoItemCatalogo(catalogo, AcaoHistoricoItemCatalogo.EstoqueRemovido), ct);

                ordem.Itens.Add(new OrdemServicoItem(
                    ordem.Id,
                    catalogo.Id,
                    item.Quantidade,
                    catalogo.Preco));
                total += item.Quantidade * catalogo.Preco;
            }

            ordem.DefinirOrcamento(valorMaoDeObra, total);
            await unitOfWork.AddAsync(ordem, ct);

            var orcamento = new Orcamento(ordem.Id, clienteId, valorMaoDeObra);
            foreach (var item in ordem.Itens)
                orcamento.AdicionarItem(item.ItemCatalogoId, item.Quantidade, item.ValorUnitario);

            await unitOfWork.AddAsync(orcamento, ct);
            await unitOfWork.AddAsync(
                new HistoricoOrdemServico(
                    ordem.Id,
                    null,
                    ordem.Status,
                    "Ordem criada.",
                    atendenteId), ct);

            await unitOfWork.CommitAsync(ct);
            return ordem.Id;
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
