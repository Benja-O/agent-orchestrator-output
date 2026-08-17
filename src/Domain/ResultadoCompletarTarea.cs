namespace Domain;

/// <summary>
/// Resultado de intentar completar una tarea. Cuando falla por RN-01, transporta cuáles
/// dependencias pendientes son las que bloquean — CA-08 pide explícitamente ese detalle, no
/// alcanza con saber que la operación falló.
/// </summary>
public sealed class ResultadoCompletarTarea : ResultadoOperacion
{
    /// <summary>
    /// Las dependencias en estado Pendiente que impiden completar la tarea. Vacía cuando
    /// <see cref="ResultadoOperacion.EsExitoso"/> es verdadero.
    /// </summary>
    public IReadOnlyCollection<TareaId> DependenciasPendientes { get; }

    private ResultadoCompletarTarea(bool esExitoso, string? mensajeError, IReadOnlyCollection<TareaId> dependenciasPendientes)
        : base(esExitoso, mensajeError)
    {
        DependenciasPendientes = dependenciasPendientes;
    }

    public static new ResultadoCompletarTarea Exito() =>
        new(true, null, Array.Empty<TareaId>());

    /// <summary>RN-01: una tarea no se completa mientras alguna dependencia siga Pendiente.</summary>
    public static ResultadoCompletarTarea Fallo(IReadOnlyCollection<TareaId> dependenciasPendientes) =>
        new(
            false,
            $"No se puede completar la tarea: tiene {dependenciasPendientes.Count} dependencia(s) pendiente(s).",
            dependenciasPendientes);

    /// <summary>La tarea que se quiso completar no existe en el grafo consultado.</summary>
    public static ResultadoCompletarTarea TareaNoEncontrada() =>
        new(false, "La tarea no existe.", Array.Empty<TareaId>());
}
