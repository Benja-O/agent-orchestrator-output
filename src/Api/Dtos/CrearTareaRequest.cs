namespace Api.Dtos;

/// <summary>
/// Request to create a new task (CA-01, CA-03).
/// </summary>
public sealed class CrearTareaRequest
{
    /// <summary>
    /// The task's title. Required and must not be empty.
    /// </summary>
    public required string Titulo { get; init; }

    /// <summary>
    /// Optional deadline in format "yyyy-MM-dd". If provided, must be a valid date.
    /// </summary>
    public string? FechaLimite { get; init; }
}
