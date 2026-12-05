namespace PayLedger.Domain.Common;

/// <summary>Base class for everything with its own identity (a table row).</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}