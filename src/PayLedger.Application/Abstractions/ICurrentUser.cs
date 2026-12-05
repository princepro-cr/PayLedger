namespace PayLedger.Application.Abstractions;

/// <summary>Who is calling the API right now.</summary>
public interface ICurrentUser
{
    Guid UserId { get; }
}