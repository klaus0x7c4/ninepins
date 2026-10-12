namespace NinePins.Contracts;

/// <summary>
/// base class of all entities: identity by <see cref="Id"/>
/// </summary>
/// <remarks>
/// the id is assigned on creation (time-ordered GUID version 7, ADR-0012), so a new entity has a stable
/// identity before it is saved and entities can be compared by id, also when one of them is an
/// NHibernate proxy
/// </remarks>
public abstract class Entity
{
    protected Entity()
    {
        Id = Guid.CreateVersion7();
    }

    public virtual Guid Id { get; protected set; }

    /// <summary>
    /// version maintained by the persistence layer, incremented on every save; 0 means the entity
    /// has not been saved yet (ADR-0012)
    /// </summary>
    public virtual int Version { get; protected set; }

    public override bool Equals(object? obj)
    {
        return obj is Entity other && Id == other.Id;
    }

    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }
}
