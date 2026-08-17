using Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Persistence;

/// <summary>
/// EF Core DbContext for tasks persistence using InMemory provider.
/// Stores tasks and their dependencies in a normalized structure to avoid issues with
/// persisting collections of value objects. The domain model is reconstructed from this
/// normalized form when reading from the database.
/// </summary>
public sealed class TareasDbContext(DbContextOptions<TareasDbContext> options) : DbContext(options)
{
    public required DbSet<TareaDb> Tareas { get; init; }
    public required DbSet<TareaDependenciaRecord> TareaDependencias { get; init; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure the TareaDb persistence entity (not the domain Tarea)
        var tareaBuilder = modelBuilder.Entity<TareaDb>();
        tareaBuilder.HasKey(t => t.Id);

        // Map TareaId value object to Guid
        tareaBuilder.Property(t => t.Id)
            .HasConversion(
                tareaId => tareaId.Valor,
                guid => TareaId.De(guid)
            );

        tareaBuilder.Property(t => t.Titulo).IsRequired();
        tareaBuilder.Property(t => t.Estado).IsRequired();
        tareaBuilder.Property(t => t.FechaLimite).IsRequired(false);

        // Configure the dependency relationship table
        var depBuilder = modelBuilder.Entity<TareaDependenciaRecord>();
        depBuilder.HasKey(d => new { d.TareaId, d.DependenciaId });

        // Map GUIDs in the dependency record
        depBuilder.Property(d => d.TareaId)
            .HasConversion(guid => guid, guid => guid);

        depBuilder.Property(d => d.DependenciaId)
            .HasConversion(guid => guid, guid => guid);
    }
}

/// <summary>
/// Persistence entity for storing task data in the database.
/// This is separate from the domain Tarea entity to avoid EF Core attempting to invoke
/// the domain constructor, which has parameters that cannot be materialized directly.
/// The repository reconstructs domain Tarea objects from this persistence form.
/// </summary>
public sealed class TareaDb
{
    public required TareaId Id { get; init; }
    public required string Titulo { get; init; }
    public DateOnly? FechaLimite { get; init; }
    public required EstadoTarea Estado { get; set; }
}

/// <summary>
/// A persistence record for task dependencies. This is not a domain entity; it's purely
/// for storing the relationship between tasks in the database. The domain layer uses
/// GrafoDeTareas and individual Tarea objects.
/// </summary>
public sealed class TareaDependenciaRecord
{
    public Guid TareaId { get; set; }
    public Guid DependenciaId { get; set; }
}
