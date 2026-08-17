namespace Api.Dtos;

/// <summary>
/// Represents a business rule violation error in HTTP responses.
/// The client can identify which rule was violated and, where applicable, what the blocking condition is.
/// </summary>
public sealed class ErrorResponse
{
    /// <summary>
    /// A human-readable error message describing the violation.
    /// </summary>
    public required string Mensaje { get; init; }

    /// <summary>
    /// The IDs of tasks that are blocking this operation (if any).
    /// For completing a task: the IDs of pending dependencies that prevent completion (CA-08).
    /// For deleting a task: the IDs of dependent tasks that prevent deletion (CA-10).
    /// Empty list if no specific blocking tasks exist.
    /// </summary>
    public List<string> TareasQueBloquean { get; init; } = [];
}
