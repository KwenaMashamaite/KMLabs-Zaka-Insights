using System.Security.Claims;
using KMLabs.ZakaInsights.Application.Security;

namespace KMLabs.ZakaInsights.Api.Auth
{
    public sealed class HttpContextCurrentUserContext : ICurrentUserContext, IUserExecutionContext, IInteractiveAgentUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private string? _executionUserId;

        public HttpContextCurrentUserContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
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
