namespace PayLedger.Application.Common.Exceptions;

/// <summary>
/// The thing doesn't exist, or it isn't yours. Both give the same answer (404),
/// so nobody can find out which wallet IDs exist.
/// </summary>
public class NotFoundException(string name, object key)
    : Exception($"{name} '{key}' was not found.");