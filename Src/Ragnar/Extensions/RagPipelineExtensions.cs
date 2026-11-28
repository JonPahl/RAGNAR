namespace Ragnar.Extensions;

/// <summary>Extensions for registering HTTP clients and configuration options.</summary>
/// <example><![CDATA[services.AddHttpClients().RegisterOptions(ctx);]]></example>
public static class RagPipelineExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers named HttpClient instances with standard resilience handlers.</summary>
        /// <returns>The service collection for chaining.</returns>
        /// <example><![CDATA[services.AddHttpClients();]]></example>
        public IServiceCollection AddHttpClients()
        {
            void RegisterClient(string name, Action<HttpClient> configure)
            {
                services.AddHttpClient(name).AddStandardResilienceHandler(opt =>
                {
                    opt.TotalRequestTimeout = new HttpTimeoutStrategyOptions { Timeout = TimeSpan.FromMinutes(5) };
                    opt.CircuitBreaker = new HttpCircuitBreakerStrategyOptions
                    {
                        BreakDuration = TimeSpan.FromMinutes(1),
                        MinimumThroughput = 3,
                        SamplingDuration = TimeSpan.FromMinutes(5)
                    };
                });
            }

            RegisterClient(nameof(OllamaServiceType.Embedding), _ =>
            { });

            return services;
        }

        /// <summary>Registers configuration binding and validation for all ollamaOption.</summary>
        /// <param name="context">Host <paramref name="context"/>.</param>
        /// <example><![CDATA[services.RegisterOptions(ctx);]]></example>
        /// <returns>Updated service collection.</returns>
        public IServiceCollection RegisterOptions(HostBuilderContext context)
        {
            Guard.Against.Null(context);
            services.AddValidatorsFromAssemblyContaining<RagnarConfig>();

            // Register all services once

            services
                .AddOptions<RagnarConfig>()
                .Bind(context.Configuration
                .GetSection("RagnarConfig"))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services
              .PostConfigure<RagnarConfig>(options => options.ApplicationOptions.SourceDirectory = options.ApplicationOptions.SourceDirectory.ExpandDirectory());

            return services;
        }
    }
}
