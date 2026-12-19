namespace Oficina.Domain.Common;

public sealed class OrcamentoNaoEncontradoException() : KeyNotFoundException("Orçamento não encontrado.");
