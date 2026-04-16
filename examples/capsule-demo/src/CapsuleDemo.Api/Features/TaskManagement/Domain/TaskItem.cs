namespace CapsuleDemo.Api.Features.TaskManagement.Domain;

/// <summary>
/// Named TaskItem to avoid collision with System.Threading.Tasks.Task.
/// </summary>
public class TaskItem
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = default!;
    public Guid ProjectId { get; private set; }
    public string AssigneeId { get; private set; } = default!;
    public DateTimeOffset CreatedAt { get; private set; }

    private TaskItem() { } // for ORM / serialization

    public static TaskItem Create(string title, Guid projectId, string assigneeId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));
        if (projectId == Guid.Empty)
            throw new ArgumentException("ProjectId is required.", nameof(projectId));
        if (string.IsNullOrWhiteSpace(assigneeId))
            throw new ArgumentException("AssigneeId is required.", nameof(assigneeId));

        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            ProjectId = projectId,
            AssigneeId = assigneeId,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
