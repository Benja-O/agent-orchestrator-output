namespace Domain;

/// <summary>
/// Una tarea del gestor. Título obligatorio, estado que nace Pendiente y avanza una sola vez
/// hacia Completada, fecha límite opcional que no participa de ninguna regla, y el conjunto
/// de tareas de las que depende (sus prerrequisitos — spec, sección 4, "vocabulario").
/// </summary>
/// <remarks>
/// La mutación del conjunto de dependencias es <c>internal</c> a propósito: declarar o quitar
/// una dependencia requiere conocer el grafo completo para descartar ciclos (RN-02), algo que
/// una tarea aislada no puede verificar por sí sola. Esa validación vive en
/// <see cref="GrafoDeTareas"/>, que es quien puede invocar estos mutadores una vez que ya
/// decidió que la operación es válida. Completar, en cambio, sí es una decisión que la propia
/// tarea puede tomar con la información de sus dependencias inmediatas, así que es pública.
/// </remarks>
public sealed class Tarea
{
    public TareaId Id { get; }

    /// <summary>Texto obligatorio, no vacío (CA-01, CA-03).</summary>
    public string Titulo { get; }

    public EstadoTarea Estado { get; private set; }

    /// <summary>Opcional e informativa: no participa de ninguna regla de negocio.</summary>
    public DateOnly? FechaLimite { get; }

    private readonly HashSet<TareaId> _dependencias;

    /// <summary>Las tareas de las que ésta depende — sus prerrequisitos (CA-02).</summary>
    public IReadOnlyCollection<TareaId> Dependencias => _dependencias;

    private Tarea(
        TareaId id,
        string titulo,
        DateOnly? fechaLimite,
        EstadoTarea estado,
        IEnumerable<TareaId> dependencias)
    {
        Id = id;
        Titulo = titulo;
        FechaLimite = fechaLimite;
        Estado = estado;
        _dependencias = new HashSet<TareaId>(dependencias);
    }

    /// <summary>
    /// Crea una tarea nueva. Genera una identidad nueva y la deja en estado Pendiente
    /// (CA-01), sin dependencias — declararlas es una operación aparte (CA-04) que sí
    /// necesita el grafo completo.
    /// </summary>
    public static ResultadoOperacion<Tarea> Crear(string titulo, DateOnly? fechaLimite = null)
    {
        // CA-03: título vacío (o solo espacios) es rechazado y no crea nada.
        if (string.IsNullOrWhiteSpace(titulo))
        {
            return ResultadoOperacion<Tarea>.Fallo(
                "El título de la tarea es obligatorio y no puede estar vacío.");
        }

        var tarea = new Tarea(
            TareaId.Nueva(),
            titulo.Trim(),
            fechaLimite,
            EstadoTarea.Pendiente,
            Array.Empty<TareaId>());

        return ResultadoOperacion<Tarea>.Exito(tarea);
    }

    /// <summary>
    /// Reconstituye una tarea ya existente tal como la guardó la persistencia — la vía de
    /// vuelta que la regla 7 del agente de dominio exige. A diferencia de <see cref="Crear"/>,
    /// no inventa una identidad nueva ni un estado inicial: recibe la identidad, el estado del
    /// ciclo de vida y el conjunto de dependencias acumulado exactamente como estaban.
    /// </summary>
    public static Tarea Reconstituir(
        TareaId id,
        string titulo,
        DateOnly? fechaLimite,
        EstadoTarea estado,
        IEnumerable<TareaId> dependencias)
    {
        return new Tarea(id, titulo, fechaLimite, estado, dependencias);
    }

    /// <summary>
    /// RN-01: una tarea no se completa mientras alguna de las tareas de las que depende
    /// siga Pendiente. Recibe las tareas-dependencia correspondientes a
    /// <see cref="Dependencias"/> (resueltas por el llamador, típicamente
    /// <see cref="GrafoDeTareas"/>) y decide con esa información. Una tarea sin dependencias
    /// —lista vacía— siempre puede completarse (CA-05).
    /// </summary>
    public ResultadoCompletarTarea Completar(IReadOnlyCollection<Tarea> dependencias)
    {
        // RN-01: lo que bloquea son los prerrequisitos pendientes, nunca los dependientes.
        var pendientes = dependencias
            .Where(dependencia => dependencia.Estado == EstadoTarea.Pendiente)
            .Select(dependencia => dependencia.Id)
            .ToList();

        if (pendientes.Count > 0)
        {
            return ResultadoCompletarTarea.Fallo(pendientes);
        }

        Estado = EstadoTarea.Completada;
        return ResultadoCompletarTarea.Exito();
    }

    /// <summary>
    /// Agrega una dependencia ya validada por <see cref="GrafoDeTareas"/> (sin ciclo, sin
    /// autodependencia). Internal: nadie fuera del dominio puede saltear esa validación.
    /// </summary>
    internal void AgregarDependenciaValidada(TareaId dependenciaId)
    {
        _dependencias.Add(dependenciaId);
    }

    /// <summary>Quita una dependencia. Idempotente: quitar una que no está no es un error.</summary>
    internal void QuitarDependencia(TareaId dependenciaId)
    {
        _dependencias.Remove(dependenciaId);
    }
}
