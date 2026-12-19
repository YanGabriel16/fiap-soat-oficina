using Oficina.Domain.Common;
using Oficina.Domain.Enums;
namespace Oficina.Domain.Entities;

public sealed class ItemCatalogo : EntidadeBase
{
    private ItemCatalogo() { }

    public ItemCatalogo(string nome, decimal preco, TipoItemCatalogo tipo, int quantidadeEstoque)
    {
        Nome = nome;
        Preco = preco;
        Tipo = tipo; QuantidadeEstoque =
         quantidadeEstoque;
    }

    public string Nome { get; private set; } = null!;
    public decimal Preco { get; private set; }
    public TipoItemCatalogo Tipo { get; private set; }
    public int QuantidadeEstoque { get; private set; }
    public int QuantidadeReservada { get; private set; }
    public int QuantidadeDisponivel => QuantidadeEstoque - QuantidadeReservada;
    
    public void Atualizar(string nome, decimal preco, TipoItemCatalogo tipo, int quantidadeEstoque)
    {
        if (quantidadeEstoque < 0)
            throw new ArgumentException("A quantidade em estoque não pode ser negativa.");

        Nome = nome;
        Preco = preco;
        Tipo = tipo;
        QuantidadeEstoque = quantidadeEstoque;
        AtualizarDataModificacao();
    }

    public void AdicionarEstoque(int quantidade)
    {
        if (quantidade <= 0)
            throw new ArgumentException("A quantidade a adicionar deve ser maior que zero.");

        QuantidadeEstoque += quantidade;
        AtualizarDataModificacao();
    }

    public void ReservarEstoque(int quantidade)
    {
        if (quantidade <= 0)
            throw new ArgumentException("A quantidade a reservar deve ser maior que zero.");

        if (quantidade > QuantidadeDisponivel)
            throw new EstoqueInsuficienteException();

        QuantidadeReservada += quantidade;
        AtualizarDataModificacao();
    }

    public void LiberarReserva(int quantidade)
    {
        if (quantidade <= 0)
            throw new ArgumentException("A quantidade a liberar deve ser maior que zero.");

        if (quantidade > QuantidadeReservada)
            throw new ConflitoException("A quantidade excede a reserva existente.");

        QuantidadeReservada -= quantidade;
        AtualizarDataModificacao();
    }

    public void ConfirmarReserva(int quantidade)
    {
        if (quantidade <= 0)
            throw new ArgumentException("A quantidade a confirmar deve ser maior que zero.");

        if (quantidade > QuantidadeReservada)
            throw new ConflitoException("A quantidade excede a reserva existente.");

        QuantidadeReservada -= quantidade;
        QuantidadeEstoque -= quantidade;
        AtualizarDataModificacao();
    }

    public void RemoverEstoque(int quantidade)
    {
        if (quantidade <= 0)
            throw new ArgumentException("A quantidade a remover deve ser maior que zero.");

        if (quantidade > QuantidadeEstoque)
            throw new ArgumentException("Estoque insuficiente.");

        QuantidadeEstoque -= quantidade;
        AtualizarDataModificacao();
    }
}
