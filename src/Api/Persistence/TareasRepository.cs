using Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Persistence;

/// <summary>
/// Repository pattern for task persistence. Handles loading tasks with their dependencies
/// reconstructed from the normalized dependency table, and saving changes back to the database.
/// </summary>
public sealed class TareasRepository(TareasDbContext dbContext)
{
    private readonly TareasDbContext _dbContext = dbContext;

    /// <summary>
    /// Load all tasks with their dependencies reconstructed from the dependency table.
    /// </summary>
    public async Task<List<Tarea>> ObtenerTodasLasTareasAsync()
    {
        var tareasDb = await _dbContext.Tareas.ToListAsync();
        var dependenciasDb = await _dbContext.TareaDependencias.ToListAsync();

        // Reconstruct each domain task with its dependencies from the persistence form
        var tareas = new List<Tarea>();
        foreach (var tareaDb in tareasDb)
        {
            var dependenciasDeEsta = dependenciasDb
                .Where(d => d.TareaId == tareaDb.Id.Valor)
                .Select(d => TareaId.De(d.DependenciaId))
                .ToList();

            var tareaReconstruida = Tarea.Reconstituir(
                tareaDb.Id,
                tareaDb.Titulo,
                tareaDb.FechaLimite,
                tareaDb.Estado,
                dependenciasDeEsta
            );

            tareas.Add(tareaReconstruida);
        }

        return tareas;
    }

    /// <summary>
    /// Persist changes to the database after a task operation.
    /// Updates the task itself and synchronizes the dependency table.
    /// </summary>
    public async Task GuardarCambiosAsync(Tarea tarea)
    {
        var tareaDb = await _dbContext.Tareas.FindAsync(tarea.Id);

        ArgumentNullException.ThrowIfNull(tareaDb);

        // Update Estado
        tareaDb.Estado = tarea.Estado;

        // Synchronize dependencies: remove old ones and add new ones
        var dependenciasActuales = await _dbContext.TareaDependencias
            .Where(d => d.TareaId == tarea.Id.Valor)
            .ToListAsync();

        _dbContext.TareaDependencias.RemoveRange(dependenciasActuales);

        var nuevasDependencias = tarea.Dependencias
            .Select(depId => new TareaDependenciaRecord
            {
                TareaId = tarea.Id.Valor,
                DependenciaId = depId.Valor
            })
            .ToList();

        _dbContext.TareaDependencias.AddRange(nuevasDependencias);

        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Persist a newly created task to the database.
    /// </summary>
    public async Task GuardarNuevaTareaAsync(Tarea tarea)
    {
        var tareaDb = new TareaDb
        {
            Id = tarea.Id,
            Titulo = tarea.Titulo,
            FechaLimite = tarea.FechaLimite,
            Estado = tarea.Estado
        };

        _dbContext.Tareas.Add(tareaDb);

        // A newly created task has no dependencies, so nothing to add to TareaDependencias

        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Delete a task from the database along with any dependency records that reference it.
    /// </summary>
    public async Task EliminarTareaAsync(TareaId tareaId)
    {
        // Remove the task
        var tarea = await _dbContext.Tareas.FindAsync(tareaId);
        if (tarea != null)
        {
            _dbContext.Tareas.Remove(tarea);
        }

        // Remove dependency records where this task is the origin or the dependency
        var dependenciasRelacionadas = await _dbContext.TareaDependencias
            .Where(d => d.TareaId == tareaId.Valor || d.DependenciaId == tareaId.Valor)
            .ToListAsync();

        _dbContext.TareaDependencias.RemoveRange(dependenciasRelacionadas);

        await _dbContext.SaveChangesAsync();
    }
}
