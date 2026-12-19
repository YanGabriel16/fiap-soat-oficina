using Oficina.Domain.Common;
using Oficina.Domain.Enums;

namespace Oficina.Domain.Entities;

public sealed class SolicitacaoPecaOrdem : EntidadeBase
{
    private SolicitacaoPecaOrdem() { }

    public SolicitacaoPecaOrdem(
        Guid ordemServicoId,
        Guid itemCatalogoId,
        int quantidadeNecessaria,
        DateTimeOffset prazoEstimadoChegada)
    {
        if (quantidadeNecessaria <= 0)
            throw new ArgumentException("A quantidade necessária deve ser maior que zero.");

        OrdemServicoId = ordemServicoId;
        ItemCatalogoId = itemCatalogoId;
        QuantidadeNecessaria = quantidadeNecessaria;
        PrazoEstimadoChegada = prazoEstimadoChegada;
        Status = StatusSolicitacaoPeca.Pendente;
    }

    public Guid OrdemServicoId { get; private set; }
    public Guid ItemCatalogoId { get; private set; }
    public int QuantidadeNecessaria { get; private set; }
    public int QuantidadeRecebida { get; private set; }
    public DateTimeOffset PrazoEstimadoChegada { get; private set; }
    public StatusSolicitacaoPeca Status { get; private set; }
    public ItemCatalogo ItemCatalogo { get; private set; } = null!;
    public OrdemServico OrdemServico { get; private set; } = null!;

    public int QuantidadePendente => QuantidadeNecessaria - QuantidadeRecebida;

    public int Receber(int quantidade)
    {
        if (quantidade <= 0)
            throw new ArgumentException("A quantidade recebida deve ser maior que zero.");

        if (Status is StatusSolicitacaoPeca.Atendida or StatusSolicitacaoPeca.Cancelada)
            throw new ConflitoException("Esta solicitação não aceita novas entradas.");

        var quantidadeAtendida = Math.Min(quantidade, QuantidadePendente);
        QuantidadeRecebida += quantidadeAtendida;
        Status = QuantidadeRecebida == QuantidadeNecessaria
            ? StatusSolicitacaoPeca.Atendida
            : StatusSolicitacaoPeca.ParcialmenteAtendida;
        AtualizarDataModificacao();
        return quantidadeAtendida;
    }

    public void Cancelar()
    {
        if (Status is StatusSolicitacaoPeca.Atendida or StatusSolicitacaoPeca.Cancelada)
            throw new ConflitoException("Esta solicitação não pode ser cancelada.");

        Status = StatusSolicitacaoPeca.Cancelada;
        AtualizarDataModificacao();
    }
}
