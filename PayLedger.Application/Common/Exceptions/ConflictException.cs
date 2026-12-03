namespace PayLedger.Application.Common.Exceptions;

/// <summary>The request clashes with something that already happened. The API returns 409.</summary>
public class ConflictException(string message) : Exception(message);