namespace CapsuleDemo.Api.Features.ProjectManagement.Domain;

public class Project
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string OwnerId { get; private set; } = default!;
    public DateTimeOffset CreatedAt { get; private set; }

    private Project() { } // for ORM / serialization

    public static Project Create(string name, string ownerId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new ArgumentException("OwnerId is required.", nameof(ownerId));

        return new Project
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            OwnerId = ownerId,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
