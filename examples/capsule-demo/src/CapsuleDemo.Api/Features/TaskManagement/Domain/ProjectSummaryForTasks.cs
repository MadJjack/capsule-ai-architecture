namespace CapsuleDemo.Api.Features.TaskManagement.Domain;

/// <summary>
/// Local read model owned by TaskManagement.
/// Populated by HandleProjectCreatedHandler responding to the ProjectCreatedEvent.
/// TaskManagement never queries ProjectManagement data directly.
/// </summary>
public class ProjectSummaryForTasks
{
    public Guid ProjectId { get; private set; }
    public string ProjectName { get; private set; } = default!;

    private ProjectSummaryForTasks() { }

    public static ProjectSummaryForTasks Create(Guid projectId, string projectName)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("ProjectId is required.", nameof(projectId));
        if (string.IsNullOrWhiteSpace(projectName))
            throw new ArgumentException("ProjectName is required.", nameof(projectName));

        return new ProjectSummaryForTasks
        {
            ProjectId = projectId,
            ProjectName = projectName.Trim()
        };
    }
}
