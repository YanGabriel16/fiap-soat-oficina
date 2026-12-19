namespace Oficina.Domain.Common;

public sealed class EstoqueInsuficienteException(string mensagem = "Estoque insuficiente.") : ConflitoException(mensagem);
