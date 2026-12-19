using Moq;
using NUnit.Framework;
using Oficina.Application.Abstractions;
using Oficina.Application.UseCases;

using Oficina.Domain.Common;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Interfaces.Repositories;

namespace Oficina.Application.Tests.Services;

[TestFixture]
public sealed class OrcamentoServiceTests
{
    [Test]
    public async Task DecidirExternamenteAsync_Aprovado_ReservaEstoqueSemBaixarFisicamente()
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

        await useCase.ExecutarNotificacaoExternaAsync(ordem.Id, StatusOrcamento.Aprovado, false, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(item.QuantidadeEstoque, Is.EqualTo(3));
            Assert.That(item.QuantidadeReservada, Is.EqualTo(2));
            Assert.That(item.QuantidadeDisponivel, Is.EqualTo(1));
            Assert.That(orcamento.Status, Is.EqualTo(StatusOrcamento.Aprovado));
            Assert.That(ordem.Status, Is.EqualTo(StatusOrdemServico.EmExecucao));
        });

        unitOfWork.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.AddAsync(It.IsAny<HistoricoItemCatalogo>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.AddAsync(It.IsAny<HistoricoOrdemServico>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void DecidirSemEspera_QuandoEstoqueInsuficiente_DeveFalharERetornarRollback()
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

        var item = new ItemCatalogo("Filtro", 25m, TipoItemCatalogo.Peca, 1);
        var orcamento = new Orcamento(ordem.Id, clienteId, 50m);
        orcamento.AdicionarItem(item.Id, 2, item.Preco);

        orcamentoRepository.Setup(x => x.ObterPorOrdemAsync(ordem.Id, It.IsAny<CancellationToken>())).ReturnsAsync(orcamento);
        ordemRepository.Setup(x => x.ObterPorIdAsync(ordem.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ordem);
        itemRepository.Setup(x => x.ObterPorIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var useCase = new DecidirOrcamentoUseCase(
            orcamentoRepository.Object,
            ordemRepository.Object,
            clienteRepository.Object,
            itemRepository.Object,
            unitOfWork.Object);

        Assert.ThrowsAsync<EstoqueInsuficienteException>(async () =>
            await useCase.ExecutarNotificacaoExternaAsync(ordem.Id, StatusOrcamento.Aprovado, false, CancellationToken.None));

        unitOfWork.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task DecidirComEspera_QuandoPecasFaltam_DeveCriarSolicitacaoEAguardarPecas()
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

        var item = new ItemCatalogo("Filtro", 25m, TipoItemCatalogo.Peca, 1);
        var orcamento = new Orcamento(ordem.Id, clienteId, 50m);
        orcamento.AdicionarItem(item.Id, 3, item.Preco);
        orcamento.InformarPrazo(DateTimeOffset.UtcNow.AddDays(10), "Faltam 2 peças.");

        orcamentoRepository.Setup(x => x.ObterPorOrdemAsync(ordem.Id, It.IsAny<CancellationToken>())).ReturnsAsync(orcamento);
        ordemRepository.Setup(x => x.ObterPorIdAsync(ordem.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ordem);
        itemRepository.Setup(x => x.ObterPorIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var useCase = new DecidirOrcamentoUseCase(
            orcamentoRepository.Object,
            ordemRepository.Object,
            clienteRepository.Object,
            itemRepository.Object,
            unitOfWork.Object);

        await useCase.ExecutarNotificacaoExternaAsync(ordem.Id, StatusOrcamento.Aprovado, true, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(orcamento.Status, Is.EqualTo(StatusOrcamento.AprovadoComEspera));
            Assert.That(ordem.Status, Is.EqualTo(StatusOrdemServico.AguardandoPecas));
            Assert.That(item.QuantidadeReservada, Is.EqualTo(1));
        });

        unitOfWork.Verify(x => x.AddAsync(It.IsAny<SolicitacaoPecaOrdem>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task AtualizarStatus_Finalizada_ConfirmaReservaEBaixaEstoque()
    {
        var ordemRepository = new Mock<IOrdemServicoRepository>();
        var itemRepository = new Mock<IItemCatalogoRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();

        var clienteId = Guid.NewGuid();
        var ordem = new OrdemServico(clienteId, Guid.NewGuid());
        ordem.AlterarStatus(StatusOrdemServico.EmDiagnostico);
        ordem.AlterarStatus(StatusOrdemServico.AguardandoAprovacao);
        ordem.AlterarStatus(StatusOrdemServico.EmExecucao);

        var item = new ItemCatalogo("Filtro", 25m, TipoItemCatalogo.Peca, 3);
        item.ReservarEstoque(2);
        ordem.Itens.Add(new OrdemServicoItem(ordem.Id, item.Id, 2, item.Preco));

        ordemRepository
            .Setup(x => x.ObterDetalhadaAsync(ordem.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ordem);
        itemRepository
            .Setup(x => x.ObterPorIdAsync(item.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var useCase = new AtualizarStatusOrdemUseCase(
            ordemRepository.Object,
            itemRepository.Object,
            unitOfWork.Object);

        await useCase.ExecutarAsync(
            ordem.Id,
            StatusOrdemServico.Finalizada,
            Guid.NewGuid(),
            "Serviço finalizado",
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(ordem.Status, Is.EqualTo(StatusOrdemServico.Finalizada));
            Assert.That(item.QuantidadeReservada, Is.Zero);
            Assert.That(item.QuantidadeEstoque, Is.EqualTo(1));
        });

        unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.AddAsync(It.IsAny<HistoricoItemCatalogo>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
