namespace Domain;

/// <summary>
/// Estado de una tarea. Toda tarea nace <see cref="Pendiente"/> (CA-01) y el único camino
/// que el dominio expone es hacia <see cref="Completada"/> — reabrir una tarea completada
/// está deliberadamente fuera de alcance del spec (sección 8), así que no hay tercer estado
/// ni transición de vuelta.
/// </summary>
public enum EstadoTarea
{
    Pendiente,
    Completada
}
