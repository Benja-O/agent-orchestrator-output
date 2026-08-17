namespace Domain;

/// <summary>
/// Resultado de intentar eliminar una tarea. Cuando falla por RN-03, transporta cuáles
/// tareas dependen de ella — el mismo criterio que CA-08 aplica a la regla de completado:
/// el llamador necesita saber qué la bloquea, no solo que fue rechazada.
/// </summary>
public sealed class ResultadoEliminarTarea : ResultadoOperacion
{
    /// <summary>
    /// Las tareas que dependen de la que se intentó eliminar. Vacía cuando
    /// <see cref="ResultadoOperacion.EsExitoso"/> es verdadero.
    /// </summary>
    public IReadOnlyCollection<TareaId> Dependientes { get; }

    private ResultadoEliminarTarea(bool esExitoso, string? mensajeError, IReadOnlyCollection<TareaId> dependientes)
        : base(esExitoso, mensajeError)
    {
        Dependientes = dependientes;
    }

    public static new ResultadoEliminarTarea Exito() =>
        new(true, null, Array.Empty<TareaId>());

    /// <summary>RN-03: no se elimina una tarea que tenga dependientes, en cualquier estado.</summary>
    public static ResultadoEliminarTarea Fallo(IReadOnlyCollection<TareaId> dependientes) =>
        new(
            false,
            $"No se puede eliminar la tarea: {dependientes.Count} tarea(s) dependen de ella.",
            dependientes);

    /// <summary>La tarea que se quiso eliminar no existe en el grafo consultado.</summary>
    public static ResultadoEliminarTarea TareaNoEncontrada() =>
        new(false, "La tarea no existe.", Array.Empty<TareaId>());
}
