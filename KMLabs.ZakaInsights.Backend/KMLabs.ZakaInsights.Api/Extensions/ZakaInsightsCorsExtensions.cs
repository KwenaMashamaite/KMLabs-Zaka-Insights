using Microsoft.AspNetCore.Cors.Infrastructure;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    /// <summary>
    /// Provides cross-origin resource sharing registration for browser clients hosted on another origin.
    /// </summary>
    public static class ZakaInsightsCorsExtensions
    {
        /// <summary>
        /// Gets the name of the CORS policy applied to the whole API.
        /// </summary>
        public const string PolicyName = "ZakaInsightsWebClients";

        /// <summary>
        /// Adds a CORS policy that allows requests from the origins listed in <c>Cors:AllowedOrigins</c>.
        /// When the list is empty, no cross-origin browser requests are allowed.
        /// Native clients such as the mobile app are not subject to CORS and are unaffected.
        /// </summary>
        /// <remarks>
        /// Clients authenticate with the bearer authorization header, so credentialed requests are not enabled.
        /// The <c>Content-Disposition</c> header is exposed so browser clients can read downloaded file names.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddZakaInsightsCors(
            this IServiceCollection services)
        {
            services.AddCors();

            // Origins are resolved when options are first built, so late configuration sources are honored.
            services
                .AddOptions<CorsOptions>()
                .Configure<IConfiguration>((options, resolvedConfiguration) =>
                {
                    var allowedOrigins = resolvedConfiguration
                        .GetSection("Cors:AllowedOrigins")
                        .Get<string[]>()
                        ?.Select(origin => origin.Trim().TrimEnd('/'))
                        .Where(origin => origin.Length > 0)
                        .ToArray()
                        ?? [];

                    options.AddPolicy(PolicyName, policy =>
                    {
                        if (allowedOrigins.Length == 0)
                        {
                            return;
                        }

                        policy
                            .WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .WithExposedHeaders("Content-Disposition");
                    });
                });

            return services;
        }
    }
}
