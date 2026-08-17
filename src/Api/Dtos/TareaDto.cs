using Domain;

namespace Api.Dtos;

/// <summary>
/// Represents a task in HTTP responses. Includes all task properties and its dependencies.
/// </summary>
public sealed class TareaDto
{
    /// <summary>
    /// The unique, stable identifier of the task.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The task's title (non-empty string, required).
    /// </summary>
    public required string Titulo { get; init; }

    /// <summary>
    /// The task's state: "Pendiente" or "Completada".
    /// </summary>
    public required string Estado { get; init; }

    /// <summary>
    /// Optional deadline (informational, doesn't participate in any business rule).
    /// </summary>
    public string? FechaLimite { get; init; }

    /// <summary>
    /// The IDs of the tasks this task depends on (its prerequisites).
    /// Empty if this task has no dependencies.
    /// </summary>
    public required List<string> Dependencias { get; init; }

    /// <summary>
    /// Create a DTO from a domain Tarea.
    /// </summary>
    public static TareaDto FromDomain(Tarea tarea)
    {
        return new TareaDto
        {
            Id = tarea.Id.Valor.ToString(),
            Titulo = tarea.Titulo,
            Estado = tarea.Estado.ToString(),
            FechaLimite = tarea.FechaLimite?.ToString("yyyy-MM-dd"),
            Dependencias = [..tarea.Dependencias
                .Select(depId => depId.Valor.ToString())]
        };
    }
}
