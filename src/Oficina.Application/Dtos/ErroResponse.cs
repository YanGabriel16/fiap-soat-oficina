namespace Oficina.Application.Dtos;

public sealed record ErroResponse(
    int Status,
    string Mensagem,
    string Caminho,
    IReadOnlyDictionary<string, string[]>? Erros = null);
