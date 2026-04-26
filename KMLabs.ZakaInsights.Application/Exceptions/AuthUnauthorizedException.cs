namespace KMLabs.ZakaInsights.Application.Exceptions
{
    public sealed class AuthUnauthorizedException : Exception
    {
        public AuthUnauthorizedException(string message)
            : base(message)
        {
        }
    }
}
