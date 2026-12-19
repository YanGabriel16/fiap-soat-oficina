using System.ComponentModel.DataAnnotations;

namespace Oficina.Application.Requests.OrdemServico;

public sealed record InformarPrazoPecasRequest(
    [Required] DateTimeOffset PrazoEstimadoChegada,
    [MaxLength(2000)] string? Observacao = null);
