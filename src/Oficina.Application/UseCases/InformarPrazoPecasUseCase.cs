using Oficina.Application.Abstractions;
using Oficina.Domain.Common;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.UseCases;

public interface IInformarPrazoPecasUseCase : IUseCase
{
    Task ExecutarAsync(Guid ordemId, DateTimeOffset prazoEstimadoChegada, string? observacao, CancellationToken ct);
}

public sealed class InformarPrazoPecasUseCase(
    IOrcamentoRepository orcamentoRepository,
    IOrdemServicoRepository ordemRepository,
    IUnitOfWork unitOfWork) : IInformarPrazoPecasUseCase
{
    public async Task ExecutarAsync(Guid ordemId, DateTimeOffset prazoEstimadoChegada, string? observacao, CancellationToken ct)
    {
        await unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var ordem = await ordemRepository.ObterPorIdAsync(ordemId, ct)
                ?? throw new OrdemNaoEncontradaException();

            if (ordem.Status != StatusOrdemServico.AguardandoAprovacao)
                throw new ConflitoException("O prazo só pode ser informado enquanto o orçamento aguarda aprovação.");

            var orcamento = await orcamentoRepository.ObterPorOrdemAsync(ordemId, ct)
                ?? throw new OrcamentoNaoEncontradoException();

            if (orcamento.Status != StatusOrcamento.Pendente)
                throw new ConflitoException("Não é possível informar prazo após a decisão do orçamento.");

            orcamento.InformarPrazo(prazoEstimadoChegada, observacao);
            await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
