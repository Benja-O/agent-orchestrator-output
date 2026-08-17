using Api.Dtos;
using Api.Persistence;
using Domain;

namespace Api.Endpoints;

/// <summary>
/// Extension methods to map task-related endpoints to the ASP.NET Core application.
/// Implements T-06 (create, list, delete), T-07 (add/remove dependencies), T-08 (complete).
/// </summary>
public static class TareasEndpoints
{
    public static void MapTareasEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tareas")
            .WithName("Tareas");

        // T-06: Create a task (CA-01, CA-03)
        group.MapPost("/", CrearTarea)
            .WithName("CrearTarea")
            .WithSummary("Crear una nueva tarea")
            .Produces<TareaDto>(StatusCodes.Status201Created)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest);

        // T-06: List all tasks with their dependencies (CA-02)
        group.MapGet("/", ListarTareas)
            .WithName("ListarTareas")
            .WithSummary("Obtener lista de todas las tareas con sus dependencias")
            .Produces<List<TareaDto>>(StatusCodes.Status200OK);

        // T-06: Delete a task (CA-10)
        group.MapDelete("/{id}", EliminarTarea)
            .WithName("EliminarTarea")
            .WithSummary("Eliminar una tarea")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        // T-07: Declare that a task depends on another (CA-04, CA-09)
        group.MapPost("/{id}/dependencias", DeclararDependencia)
            .WithName("DeclararDependencia")
            .WithSummary("Declarar que una tarea depende de otra")
            .Produces(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        // T-07: Remove a dependency from a task (CA-04)
        group.MapDelete("/{id}/dependencias/{dependenciaId}", QuitarDependencia)
            .WithName("QuitarDependencia")
            .WithSummary("Quitar una dependencia de una tarea")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        // T-08: Complete a task (CA-05, CA-06, CA-07, CA-08)
        group.MapPost("/{id}/completar", CompletarTarea)
            .WithName("CompletarTarea")
            .WithSummary("Marcar una tarea como completada")
            .Produces(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// T-06, CA-01, CA-03: Create a new task with a title and optional deadline.
    /// Validates that the title is not empty; returns 400 with error details if it is.
    /// The task is created in Pendiente state and stored in the database.
    /// </summary>
    private static async Task<IResult> CrearTarea(
        CrearTareaRequest request,
        TareasRepository repository)
    {
        // Validate title: must not be empty or whitespace (CA-03)
        if (string.IsNullOrWhiteSpace(request.Titulo))
        {
            return Results.BadRequest(new ErrorResponse
            {
                Mensaje = "El título de una tarea no puede estar vacío."
            });
        }

        // Parse optional deadline (CA-01)
        DateOnly? fechaLimite = null;
        if (!string.IsNullOrWhiteSpace(request.FechaLimite))
        {
            if (!DateOnly.TryParse(request.FechaLimite, out var parsed))
            {
                return Results.BadRequest(new ErrorResponse
                {
                    Mensaje = "La fecha límite debe estar en formato yyyy-MM-dd."
                });
            }
            fechaLimite = parsed;
        }

        // Create the task using the domain's factory method
        var resultado = Tarea.Crear(request.Titulo, fechaLimite);
        if (!resultado.EsExitoso)
        {
            return Results.BadRequest(new ErrorResponse
            {
                Mensaje = resultado.MensajeError ?? "Error al crear la tarea."
            });
        }

        var nuevaTarea = resultado.Valor;

        // Persist to database
        await repository.GuardarNuevaTareaAsync(nuevaTarea);

        // Return the created task with 201 Created
        return Results.Created($"/api/tareas/{nuevaTarea.Id.Valor}", TareaDto.FromDomain(nuevaTarea));
    }

    /// <summary>
    /// T-06, CA-02: List all tasks with their dependencies.
    /// Returns an empty list if no tasks exist.
    /// </summary>
    private static async Task<IResult> ListarTareas(TareasRepository repository)
    {
        var tareas = await repository.ObtenerTodasLasTareasAsync();
        var dtos = tareas.Select(TareaDto.FromDomain).ToList();
        return Results.Ok(dtos);
    }

    /// <summary>
    /// T-06, CA-10: Delete a task if no other tasks depend on it.
    /// If the task has dependents, returns 400 with the list of blocking tasks.
    /// If the task doesn't exist, returns 404.
    /// </summary>
    private static async Task<IResult> EliminarTarea(
        string id,
        TareasRepository repository)
    {
        // Parse the task ID
        if (!Guid.TryParse(id, out var guid))
        {
            return Results.NotFound();
        }

        var tareaId = TareaId.De(guid);

        // Load all tasks to build the domain graph
        var todasLasTareas = await repository.ObtenerTodasLasTareasAsync();
        var grafo = new GrafoDeTareas(todasLasTareas);

        // Try to delete the task (RN-03)
        var resultado = grafo.EliminarTarea(tareaId);

        if (!resultado.EsExitoso)
        {
            // If deletion is blocked by dependents, return 400 with the blocking tasks
            var dependientes = resultado.Dependientes.Select(tid => tid.Valor.ToString()).ToList();
            return Results.BadRequest(new ErrorResponse
            {
                Mensaje = resultado.MensajeError ?? "No se puede eliminar la tarea.",
                TareasQueBloquean = dependientes
            });
        }

        // Task was successfully deleted from the graph; persist the change
        await repository.EliminarTareaAsync(tareaId);

        return Results.NoContent();
    }

    /// <summary>
    /// T-07, CA-04, CA-09: Declare that a task depends on another.
    /// The dependency is rejected if it would create a cycle (RN-02).
    /// If either task doesn't exist, returns 404.
    /// </summary>
    private static async Task<IResult> DeclararDependencia(
        string id,
        DeclararDependenciaRequest request,
        TareasRepository repository)
    {
        // Parse task IDs
        if (!Guid.TryParse(id, out var origenGuid) || !Guid.TryParse(request.DependenciaId, out var dependenciaGuid))
        {
            return Results.NotFound();
        }

        var origenId = TareaId.De(origenGuid);
        var dependenciaId = TareaId.De(dependenciaGuid);

        // Load all tasks to build the domain graph
        var todasLasTareas = await repository.ObtenerTodasLasTareasAsync();
        var grafo = new GrafoDeTareas(todasLasTareas);

        // Try to declare the dependency (RN-02: cycle detection)
        var resultado = grafo.DeclararDependencia(origenId, dependenciaId);

        if (!resultado.EsExitoso)
        {
            return Results.BadRequest(new ErrorResponse
            {
                Mensaje = resultado.MensajeError ?? "No se puede declarar la dependencia."
            });
        }

        // Dependency was successfully added; persist the changes
        var tareaActualizada = todasLasTareas.First(t => t.Id == origenId);
        await repository.GuardarCambiosAsync(tareaActualizada);

        return Results.Ok();
    }

    /// <summary>
    /// T-07, CA-04: Remove a dependency from a task.
    /// If the task or dependency doesn't exist, returns 404.
    /// </summary>
    private static async Task<IResult> QuitarDependencia(
        string id,
        string dependenciaId,
        TareasRepository repository)
    {
        // Parse task IDs
        if (!Guid.TryParse(id, out var origenGuid) || !Guid.TryParse(dependenciaId, out var depGuid))
        {
            return Results.NotFound();
        }

        var origenId = TareaId.De(origenGuid);
        var depId = TareaId.De(depGuid);

        // Load all tasks to build the domain graph
        var todasLasTareas = await repository.ObtenerTodasLasTareasAsync();
        var grafo = new GrafoDeTareas(todasLasTareas);

        // Try to remove the dependency
        var resultado = grafo.QuitarDependencia(origenId, depId);

        if (!resultado.EsExitoso)
        {
            return Results.BadRequest(new ErrorResponse
            {
                Mensaje = resultado.MensajeError ?? "No se puede quitar la dependencia."
            });
        }

        // Dependency was successfully removed; persist the changes
        var tareaActualizada = todasLasTareas.First(t => t.Id == origenId);
        await repository.GuardarCambiosAsync(tareaActualizada);

        return Results.NoContent();
    }

    /// <summary>
    /// T-08, CA-05, CA-06, CA-07, CA-08: Complete a task.
    /// The task can only be completed if all its dependencies are in Completada state (RN-01).
    /// If the task is blocked, returns 400 with the list of pending dependencies (CA-08).
    /// </summary>
    private static async Task<IResult> CompletarTarea(
        string id,
        TareasRepository repository)
    {
        // Parse the task ID
        if (!Guid.TryParse(id, out var guid))
        {
            return Results.NotFound();
        }

        var tareaId = TareaId.De(guid);

        // Load all tasks to build the domain graph
        var todasLasTareas = await repository.ObtenerTodasLasTareasAsync();
        var grafo = new GrafoDeTareas(todasLasTareas);

        // Try to complete the task (RN-01: check pending dependencies)
        var resultado = grafo.CompletarTarea(tareaId);

        if (!resultado.EsExitoso)
        {
            // If completion is blocked by pending dependencies, return 400 with them
            var dependenciasPendientes = resultado.DependenciasPendientes
                .Select(tid => tid.Valor.ToString())
                .ToList();
            return Results.BadRequest(new ErrorResponse
            {
                Mensaje = resultado.MensajeError ?? "No se puede completar la tarea.",
                TareasQueBloquean = dependenciasPendientes
            });
        }

        // Task was successfully completed; persist the changes
        var tareaActualizada = todasLasTareas.First(t => t.Id == tareaId);
        await repository.GuardarCambiosAsync(tareaActualizada);

        return Results.Ok();
    }
}
