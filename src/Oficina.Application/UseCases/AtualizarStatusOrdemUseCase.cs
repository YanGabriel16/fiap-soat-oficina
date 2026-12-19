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
