namespace KMLabs.ZakaInsights.Application.Exceptions
{
    public sealed class AuthConflictException : Exception
    {
        public AuthConflictException(string message)
            : base(message)
        {
        }
    }
}
