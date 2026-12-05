namespace PayLedger.Domain.Exceptions;

/// <summary>
/// Thrown when a business rule is broken, e.g. a negative amount.
/// Later, the API will turn this into a 400 Bad Request.
/// </summary>
public class DomainException(string message) : Exception(message);