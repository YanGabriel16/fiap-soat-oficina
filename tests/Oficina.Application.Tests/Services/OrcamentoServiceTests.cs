using Moq;
using NUnit.Framework;
using Oficina.Application.Abstractions;
using Oficina.Application.UseCases;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.Tests.Services;

[TestFixture]
public sealed class OrcamentoServiceTests
{
    [Test]
    public async Task DecidirExternamenteAsync_Recusado_RestituiEstoqueEConfirmaTransacao()
    {
        var ordemRepository = new Mock<IOrdemServicoRepository>();
        var orcamentoRepository = new Mock<IOrcamentoRepository>();
        var clienteRepository = new Mock<IClienteRepository>();
        var itemRepository = new Mock<IItemCatalogoRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();

        var clienteId = Guid.NewGuid();
        var ordem = new OrdemServico(clienteId, Guid.NewGuid());
        ordem.AlterarStatus(StatusOrdemServico.EmDiagnostico);
        ordem.AlterarStatus(StatusOrdemServico.AguardandoAprovacao);

        var item = new ItemCatalogo("Filtro", 25m, TipoItemCatalogo.Peca, 3);
        var orcamento = new Orcamento(ordem.Id, clienteId, 50m);
        orcamento.AdicionarItem(item.Id, 2, item.Preco);

        orcamentoRepository
            .Setup(x => x.ObterPorOrdemAsync(ordem.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(orcamento);
        ordemRepository
            .Setup(x => x.ObterPorIdAsync(ordem.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ordem);
        itemRepository
            .Setup(x => x.ObterPorIdAsync(item.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var useCase = new DecidirOrcamentoUseCase(
            orcamentoRepository.Object,
            ordemRepository.Object,
            clienteRepository.Object,
            itemRepository.Object,
            unitOfWork.Object);

        await useCase.ExecutarNotificacaoExternaAsync(ordem.Id, StatusOrcamento.Recusado, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(item.QuantidadeEstoque, Is.EqualTo(5));
            Assert.That(orcamento.Status, Is.EqualTo(StatusOrcamento.Recusado));
            Assert.That(ordem.Status, Is.EqualTo(StatusOrdemServico.Recebida));
        });

        unitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.AddAsync(It.IsAny<HistoricoItemCatalogo>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.AddAsync(It.IsAny<HistoricoOrdemServico>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
