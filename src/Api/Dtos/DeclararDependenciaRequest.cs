namespace Api.Dtos;

/// <summary>
/// Request to declare that a task depends on another (CA-04).
/// After this operation, the task identified by the route parameter cannot be completed
/// until the task identified by dependenciaId is completed.
/// </summary>
public sealed class DeclararDependenciaRequest
{
    /// <summary>
    /// The ID of the task that is a prerequisite for the task in the route.
    /// Must be an existing task's ID.
    /// </summary>
    public required string DependenciaId { get; init; }
}
