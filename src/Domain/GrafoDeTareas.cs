namespace Domain;

/// <summary>
/// El grafo dirigido de tareas y dependencias (spec, sección 4: "el conjunto de tareas y
/// dependencias forma un grafo dirigido"). Es el punto de entrada para toda operación que
/// no pueda decidirse mirando una sola tarea: declarar o quitar una dependencia (necesita
/// descartar ciclos en todo el grafo, RN-02), completar una tarea (necesita resolver sus
/// dependencias inmediatas a objetos concretos) y eliminar una tarea (necesita saber si
/// alguna otra depende de ella, RN-03).
/// </summary>
/// <remarks>
/// Se construye a partir de las tareas que el llamador ya tiene en memoria — típicamente,
/// todo lo que la API cargó de la persistencia para este request — y no conoce nada de cómo
/// se guardaron ni de cómo se van a volver a guardar. Las mutaciones ocurren sobre las
/// instancias de <see cref="Tarea"/> recibidas; es responsabilidad del llamador persistirlas
/// después de una operación exitosa.
/// </remarks>
public sealed class GrafoDeTareas
{
    private readonly Dictionary<TareaId, Tarea> _tareas;

    public GrafoDeTareas(IEnumerable<Tarea> tareas)
    {
        _tareas = tareas.ToDictionary(tarea => tarea.Id);
    }

    /// <summary>Todas las tareas del grafo, cada una con sus dependencias (CA-02).</summary>
    public IReadOnlyCollection<Tarea> Tareas => _tareas.Values;

    /// <summary>
    /// Declara que <paramref name="origenId"/> depende de <paramref name="dependenciaId"/>
    /// (CA-04). Rechaza la autodependencia y cualquier dependencia que cerraría un ciclo,
    /// incluyendo el indirecto (RN-02, CA-09): si la tarea destino ya puede llegar, siguiendo
    /// dependencias existentes, hasta el origen, agregar este borde cerraría el círculo.
    /// </summary>
    public ResultadoOperacion DeclararDependencia(TareaId origenId, TareaId dependenciaId)
    {
        // RN-02: una tarea no puede depender de sí misma — el caso de ciclo más directo.
        if (origenId == dependenciaId)
        {
            return ResultadoOperacion.Fallo("Una tarea no puede depender de sí misma.");
        }

        if (!_tareas.ContainsKey(origenId))
        {
            return ResultadoOperacion.Fallo("La tarea de origen no existe.");
        }

        if (!_tareas.ContainsKey(dependenciaId))
        {
            return ResultadoOperacion.Fallo("La tarea dependencia no existe.");
        }

        // RN-02: si la dependencia propuesta ya puede llegar transitivamente hasta el
        // origen, agregar origen -> dependencia cerraría un ciclo.
        if (ExisteCaminoDeDependencias(dependenciaId, origenId))
        {
            return ResultadoOperacion.Fallo(
                "No se puede declarar la dependencia: cerraría un ciclo entre las tareas.");
        }

        _tareas[origenId].AgregarDependenciaValidada(dependenciaId);
        return ResultadoOperacion.Exito();
    }

    /// <summary>Quita una dependencia declarada previamente (CA-04).</summary>
    public ResultadoOperacion QuitarDependencia(TareaId origenId, TareaId dependenciaId)
    {
        if (!_tareas.TryGetValue(origenId, out var origen))
        {
            return ResultadoOperacion.Fallo("La tarea de origen no existe.");
        }

        origen.QuitarDependencia(dependenciaId);
        return ResultadoOperacion.Exito();
    }

    /// <summary>
    /// Completa una tarea (RN-01): resuelve sus dependencias inmediatas a las instancias
    /// concretas del grafo y delega la decisión en la propia tarea.
    /// </summary>
    public ResultadoCompletarTarea CompletarTarea(TareaId id)
    {
        if (!_tareas.TryGetValue(id, out var tarea))
        {
            return ResultadoCompletarTarea.TareaNoEncontrada();
        }

        var dependencias = tarea.Dependencias
            .Where(_tareas.ContainsKey)
            .Select(dependenciaId => _tareas[dependenciaId])
            .ToList();

        return tarea.Completar(dependencias);
    }

    /// <summary>
    /// Elimina una tarea (RN-03, CA-10). Rechazada si alguna otra tarea depende de ella, sin
    /// importar el estado de ninguna de las dos: una tarea Completada que sigue siendo
    /// prerrequisito de otra tampoco se elimina.
    /// </summary>
    public ResultadoEliminarTarea EliminarTarea(TareaId id)
    {
        if (!_tareas.ContainsKey(id))
        {
            return ResultadoEliminarTarea.TareaNoEncontrada();
        }

        // RN-03: los dependientes de la tarea son las que la bloquean, sin importar su estado.
        var dependientes = _tareas.Values
            .Where(tarea => tarea.Dependencias.Contains(id))
            .Select(tarea => tarea.Id)
            .ToList();

        if (dependientes.Count > 0)
        {
            return ResultadoEliminarTarea.Fallo(dependientes);
        }

        _tareas.Remove(id);
        return ResultadoEliminarTarea.Exito();
    }

    /// <summary>
    /// Recorre el grafo de dependencias en profundidad partiendo de <paramref name="desde"/>
    /// para determinar si puede llegar hasta <paramref name="hasta"/> siguiendo bordes
    /// "depende de" existentes. Usado por RN-02 para detectar ciclos antes de agregar un
    /// borde nuevo.
    /// </summary>
    private bool ExisteCaminoDeDependencias(TareaId desde, TareaId hasta)
    {
        var visitados = new HashSet<TareaId>();
        var pendientesPorVisitar = new Stack<TareaId>();
        pendientesPorVisitar.Push(desde);

        while (pendientesPorVisitar.Count > 0)
        {
            var actual = pendientesPorVisitar.Pop();

            if (actual == hasta)
            {
                return true;
            }

            if (!visitados.Add(actual))
            {
                continue;
            }

            if (_tareas.TryGetValue(actual, out var tarea))
            {
                foreach (var dependenciaId in tarea.Dependencias)
                {
                    pendientesPorVisitar.Push(dependenciaId);
                }
            }
        }

        return false;
    }
}
