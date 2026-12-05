using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;

namespace Server.Runtime
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddZirconWorldHost(
            this IServiceCollection services,
            Action<WorldHostOptions> configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            WorldHostOptions options = new WorldHostOptions();
            configure?.Invoke(options);

            services.TryAddSingleton(options);
            services.TryAddSingleton<ISystemClock, SystemClock>();
            services.TryAddSingleton<IServerTelemetry>(sp => new ServerTelemetry(sp.GetRequiredService<WorldHostOptions>().WorldId));
            services.TryAddSingleton<MapShardScheduler>();
            services.TryAddSingleton<CrossMapTransferCoordinator>();
            services.TryAddSingleton<IMapRegistry, MapRegistry>();
            services.TryAddSingleton<IAccountSessionService, AccountSessionService>();
            services.TryAddSingleton<IEconomyService, EconomyService>();
            services.TryAddSingleton<IEventScheduler, EventScheduler>();
            services.TryAddSingleton<ServerWorldHost>();

            return services;
        }
    }
}
