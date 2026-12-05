namespace PayLedger.Domain.Exceptions;

/// <summary>Not enough money for a debit. The API will return 422 for this.</summary>
public class InsufficientFundsException(string message) : DomainException(message);