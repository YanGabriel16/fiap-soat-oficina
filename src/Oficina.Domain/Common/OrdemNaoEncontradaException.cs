namespace Oficina.Domain.Common;

public sealed class OrdemNaoEncontradaException() : KeyNotFoundException("Ordem de serviço não encontrada.");
