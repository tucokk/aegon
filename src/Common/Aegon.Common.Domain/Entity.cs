namespace Aegon.Common.Domain;

public abstract class Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected Entity()
    {
    }
    
#pragma warning disable S2365
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.ToList();
#pragma warning restore S2365

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    public void Raise(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }
}