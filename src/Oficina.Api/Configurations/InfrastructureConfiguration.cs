using Oficina.Application.Abstractions;
using Oficina.Domain.Interfaces.Repositories;
using Oficina.Infra.Data.Context;
using Oficina.Infra.Data.Repositories;

namespace Oficina.Api.Configurations;

public static class InfrastructureConfiguration
{
    public static IServiceCollection AddInfrastructureConfiguration(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IVeiculoRepository, VeiculoRepository>();
        services.AddScoped<IItemCatalogoRepository, ItemCatalogoRepository>();
        services.AddScoped<IOrdemServicoRepository, OrdemServicoRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IOrcamentoRepository, OrcamentoRepository>();
        services.AddScoped<IRelatorioRepository, RelatorioRepository>();
        services.AddScoped<IHistoricoItemCatalogoRepository, HistoricoItemCatalogoRepository>();
        services.AddScoped<ISolicitacaoPecaOrdemRepository, SolicitacaoPecaOrdemRepository>();

        return services;
    }
}
