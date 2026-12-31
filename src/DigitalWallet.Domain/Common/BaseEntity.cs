namespace DigitalWallet.Domain.Common;

public abstract class BaseEntity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; protected set; }

    public DateTime CreatedAt { get; protected set; }

    public DateTime? UpdatedAt { get; protected set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // EF Core için
    protected BaseEntity()
    {
    }

    protected BaseEntity(Guid? id)
    {
        if (id.HasValue && id.Value == Guid.Empty)
        {
            throw new Exceptions.DomainException("Kimlik (Id) boş olamaz.");
        }

        Id = id ?? Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
    }

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Touch() => UpdatedAt = DateTime.UtcNow;
}
