using Microsoft.Extensions.DependencyInjection;
using Oficina.Application.Services;
using Oficina.Domain.Interfaces.Repositories;
using Oficina.Domain.Interfaces.Services;
using Oficina.Application.Abstractions;

namespace Oficina.Application.Configurations;

public static class ServiceConfiguration
{
    public static IServiceCollection AddServiceConfiguration(this IServiceCollection services)
    {
        #region Services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<IVeiculoService, VeiculoService>();
        services.AddScoped<IItemCatalogoService, ItemCatalogoService>();
        services.AddScoped<IOrdemServicoService, OrdemServicoService>();
        services.AddScoped<IOrcamentoService, OrcamentoService>();
        services.AddScoped<IHistoricoOrdemServicoService, HistoricoOrdemServicoService>();
        services.AddScoped<IRelatorioService, RelatorioService>();

        var useCases = typeof(IUseCase).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false }
                && typeof(IUseCase).IsAssignableFrom(type));

        foreach (var useCase in useCases)
        {
            services.AddScoped(useCase);

            foreach (var contract in useCase.GetInterfaces()
                .Where(type => type != typeof(IUseCase) && typeof(IUseCase).IsAssignableFrom(type)))
                services.AddScoped(contract, useCase);
        }
        #endregion

        return services;
    }
}
