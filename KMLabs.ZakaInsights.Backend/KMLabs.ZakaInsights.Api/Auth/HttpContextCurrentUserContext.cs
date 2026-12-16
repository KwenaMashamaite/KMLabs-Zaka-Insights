using System.Security.Claims;
using KMLabs.ZakaInsights.Application.Security;

namespace KMLabs.ZakaInsights.Api.Auth
{
    public sealed class HttpContextCurrentUserContext : ICurrentUserContext, IUserExecutionContext, IInteractiveAgentUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration? _configuration;
        private string? _executionUserId;

        /// <summary>Creates the current user context from the authenticated request.</summary>
        /// <param name="httpContextAccessor">The current HTTP request, if available.</param>
        /// <param name="configuration">Host configuration for provisioned SuperAdmin accounts.</param>
        public HttpContextCurrentUserContext(IHttpContextAccessor httpContextAccessor, IConfiguration? configuration = null)
        {
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        /// <inheritdoc />
        public string? AuthenticatedUserId
        {
            get
            {
                var principal = _httpContextAccessor.HttpContext?.User;
                if (_executionUserId is not null || principal?.Identity?.IsAuthenticated != true)
                {
                    return null;
                }

                return principal.FindFirstValue(ClaimTypes.NameIdentifier);
            }
        }

        /// <inheritdoc />
        public bool IsSuperAdminSession => _executionUserId is null &&
            SuperAdminSessionAuthorizationHandler.IsAuthorizedSession(_httpContextAccessor.HttpContext?.User, _configuration);

        public string UserId
        {
            get
            {
                var userId = _executionUserId ??
                    _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(userId))
                {
                    throw new UnauthorizedAccessException("A signed-in user is required.");
                }

                return userId;
            }
        }

        public IDisposable BeginScope(string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            var previousUserId = _executionUserId;
            _executionUserId = userId;

            return new ExecutionScope(() => _executionUserId = previousUserId);
        }

        private sealed class ExecutionScope : IDisposable
        {
            private readonly Action _dispose;
            private bool _isDisposed;

            public ExecutionScope(Action dispose)
            {
                _dispose = dispose;
            }

            public void Dispose()
            {
                if (_isDisposed)
                {
                    return;
                }

                _dispose();
                _isDisposed = true;
            }
        }
    }
}
