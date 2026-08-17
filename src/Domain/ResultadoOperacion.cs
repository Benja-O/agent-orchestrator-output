namespace Domain;

/// <summary>
/// Resultado de una operación de dominio que puede fallar por violar una regla de negocio.
/// El dominio no lanza excepciones para estos casos: el llamador inspecciona
/// <see cref="EsExitoso"/> y, si falló, lee <see cref="MensajeError"/>. La capa de API
/// necesita ese detalle para responderle al usuario, no solo un booleano.
/// </summary>
public class ResultadoOperacion
{
    public bool EsExitoso { get; }

    public string? MensajeError { get; }

    protected ResultadoOperacion(bool esExitoso, string? mensajeError)
    {
        EsExitoso = esExitoso;
        MensajeError = mensajeError;
    }

    public static ResultadoOperacion Exito() => new(true, null);

    public static ResultadoOperacion Fallo(string mensajeError) => new(false, mensajeError);
}

/// <summary>
/// Variante de <see cref="ResultadoOperacion"/> que además transporta un valor cuando la
/// operación tiene éxito — por ejemplo, la tarea recién creada.
/// </summary>
public sealed class ResultadoOperacion<T> : ResultadoOperacion
{
    private readonly T? _valor;

    /// <summary>
    /// El valor producido por la operación. Leerlo cuando <see cref="ResultadoOperacion.EsExitoso"/>
    /// es falso es un error de uso del llamador, no una regla de negocio: no hay valor que
    /// devolver porque la operación no llegó a producirlo.
    /// </summary>
    public T Valor => EsExitoso
        ? _valor!
        : throw new InvalidOperationException(
            "No se puede leer el valor de un resultado fallido. Revisá EsExitoso antes de leer Valor.");

    private ResultadoOperacion(bool esExitoso, T? valor, string? mensajeError)
        : base(esExitoso, mensajeError)
    {
        _valor = valor;
    }

    public static ResultadoOperacion<T> Exito(T valor) => new(true, valor, null);

    public static new ResultadoOperacion<T> Fallo(string mensajeError) => new(false, default, mensajeError);
}
