using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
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
            services.AddScoped<IAuthPasswordHasher, AspNetAuthPasswordHasher>();
            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();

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
            services.AddAuthorization(options =>
            {
                var sessionPolicyBuilder = new AuthorizationPolicyBuilder();
                sessionPolicyBuilder.RequireAuthenticatedUser();
                sessionPolicyBuilder.RequireAssertion(context =>
                    !context.User.HasClaim(
                        "credential_type",
                        "personal_access_token"));

                var sessionOnlyPolicy = sessionPolicyBuilder.Build();
                options.DefaultPolicy = sessionOnlyPolicy;
                options.AddPolicy(
                    AuthorizationPolicies.SessionOnly,
                    sessionOnlyPolicy);

                options.AddPolicy(AuthorizationPolicies.BudgetRead, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(context, "budgets:read"));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetWrite, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(context, "budgets:write"));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetProposalRead, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(context, "budget-proposal:read"));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetItemsRead, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(context, "budget-items:read"));
                });

                options.AddPolicy(AuthorizationPolicies.BudgetItemsWrite, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        HasSessionOrScope(context, "budget-items:write"));
                });

                options.AddPolicy(
                    AuthorizationPolicies.BudgetItemTransactionsRead,
                    policy =>
                    {
                        policy.RequireAuthenticatedUser();
                        policy.RequireAssertion(context =>
                            HasSessionOrScope(
                                context,
                                "budget-item-transactions:read"));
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
