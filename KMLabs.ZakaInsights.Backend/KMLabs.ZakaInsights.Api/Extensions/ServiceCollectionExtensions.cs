using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    /// <summary>
    /// Provides API dependency and authorization registration.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds API request context, authentication support, and external identity validation.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            services.AddScoped<HttpContextCurrentUserContext>();
            services.AddScoped<ICurrentUserContext>(provider => provider.GetRequiredService<HttpContextCurrentUserContext>());
            services.AddScoped<IUserExecutionContext>(provider => provider.GetRequiredService<HttpContextCurrentUserContext>());
            services.AddScoped<IInteractiveAgentUserContext>(provider => provider.GetRequiredService<HttpContextCurrentUserContext>());
            services.AddScoped<IAuthPasswordHasher, AspNetAuthPasswordHasher>();
            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();

            return services;
        }

        /// <summary>
        /// Adds bearer token and trusted integration API key authentication.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The application configuration containing the integration API key.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddZakaInsightsAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<IntegrationApiKeyOptions>(
                configuration.GetSection(IntegrationApiKeyOptions.SectionName));

            services
                .AddAuthentication(BearerTokenAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, BearerTokenAuthenticationHandler>(
                    BearerTokenAuthenticationHandler.SchemeName,
                    options =>
                    {
                    })
                .AddScheme<AuthenticationSchemeOptions, IntegrationApiKeyAuthenticationHandler>(
                    IntegrationApiKeyAuthenticationHandler.SchemeName,
                    options =>
                    {
                    });

            return services;
        }

        /// <summary>
        /// Adds authorization policies for signed-in sessions and granular personal access token permissions.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddZakaInsightsAuthorization(
            this IServiceCollection services)
        {
            services.AddSingleton<IAuthorizationHandler, SuperAdminSessionAuthorizationHandler>();
            services.AddAuthorization(options =>
            {
                var integrationApiKeyPolicyBuilder = new AuthorizationPolicyBuilder(
                    IntegrationApiKeyAuthenticationHandler.SchemeName);
                integrationApiKeyPolicyBuilder.RequireAuthenticatedUser();
                integrationApiKeyPolicyBuilder.RequireClaim(
                    "credential_type",
                    "integration_api_key");

                options.AddPolicy(
                    AuthorizationPolicies.IntegrationApiKey,
                    integrationApiKeyPolicyBuilder.Build());

                var sessionPolicyBuilder = new AuthorizationPolicyBuilder();
                sessionPolicyBuilder.RequireAuthenticatedUser();
                sessionPolicyBuilder.RequireAssertion(context =>
                    !context.User.HasClaim(
                        "credential_type",
                        "personal_access_token"));

                var sessionOnlyPolicy = sessionPolicyBuilder.Build();
                options.AddPolicy(AuthorizationPolicies.SuperAdminSession, policy => policy
                    .AddAuthenticationSchemes(BearerTokenAuthenticationHandler.SchemeName)
                    .RequireAuthenticatedUser()
                    .AddRequirements(new SuperAdminSessionRequirement()));
                options.DefaultPolicy = sessionOnlyPolicy;
                options.AddPolicy(
                    AuthorizationPolicies.SessionOnly,
                    sessionOnlyPolicy);

                options.AddPolicy(AuthorizationPolicies.BudgetRead, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(
                            context,
                            PersonalAccessTokenPermissionNames.BudgetsRead));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetWrite, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(
                            context,
                            PersonalAccessTokenPermissionNames.BudgetsWrite));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetProposalRead, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(
                            context,
                            PersonalAccessTokenPermissionNames.BudgetProposalRead));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetItemsRead, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(
                            context,
                            PersonalAccessTokenPermissionNames.BudgetItemsRead));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetItemsWrite, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(
                            context,
                            PersonalAccessTokenPermissionNames.BudgetItemsWrite));
                });

                options.AddPolicy(
                    AuthorizationPolicies.BudgetItemTransactionsRead,
                    policy =>
                    {
                        policy.RequireAuthenticatedUser();
                        policy.RequireAssertion(context =>
                            HasSessionOrScope(
                                context,
                                PersonalAccessTokenPermissionNames.BudgetItemTransactionsRead));
                    });
            });

            return services;
        }

        private static bool HasSessionOrScope(
            AuthorizationHandlerContext context,
            string scope)
        {
            return context.User.HasClaim("credential_type", "session") ||
                context.User.HasClaim("scope", scope);
        }
    }
}
