namespace Domain;

/// <summary>
/// Identidad de una tarea. Envuelve un <see cref="Guid"/> en lugar de exponerlo crudo para
/// que "id de tarea" sea un tipo del dominio, no un valor primitivo intercambiable con
/// cualquier otro Guid del sistema.
/// </summary>
/// <remarks>
/// Hay dos vías para obtener una instancia, y son deliberadamente distintas:
/// <see cref="Nueva"/> inventa una identidad para una tarea que se está creando por primera
/// vez, y <see cref="De"/> reconstituye una identidad que ya existía. Confundirlas es el
/// fallo descrito en la regla 7 del agente de dominio: si la única vía fuera
/// <see cref="Nueva"/>, reconstruir una tarea guardada le asignaría un id distinto del que el
/// cliente ya recibió.
/// </remarks>
public readonly record struct TareaId
{
    public Guid Valor { get; }

    private TareaId(Guid valor)
    {
        Valor = valor;
    }

    /// <summary>Genera una identidad nueva para una tarea que todavía no existe.</summary>
    public static TareaId Nueva() => new(Guid.NewGuid());

    /// <summary>
    /// Reconstituye una identidad ya existente — la vía de vuelta desde la persistencia.
    /// No genera nada nuevo: preserva el id exacto que la tarea tenía.
    /// </summary>
    public static TareaId De(Guid valor)
    {
        if (valor == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de una tarea no puede ser Guid.Empty.",
                nameof(valor));
        }

        return new TareaId(valor);
    }

    public override string ToString() => Valor.ToString();
}
