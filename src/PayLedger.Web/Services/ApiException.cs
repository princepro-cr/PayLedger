namespace PayLedger.Web.Services;

/// <summary>The API said no. Message is safe to show to the user.</summary>
public sealed class ApiException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
