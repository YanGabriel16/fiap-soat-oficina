using Oficina.Domain.Enums;

namespace Oficina.Application.Requests.OrdemServico;

public sealed record DecidirOrcamentoRequest(StatusOrcamento Decisao, bool AceitaEspera = false);
