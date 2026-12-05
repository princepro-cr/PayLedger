namespace PayLedger.Application.Common.Exceptions;

/// <summary>Wrong credentials. The API returns 401.</summary>
public class UnauthorizedException(string message) : Exception(message);