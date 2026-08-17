import { useState } from "react";
import type { SubmitEvent } from "react";

interface TaskFormProps {
  onCrear: (titulo: string, fechaLimite: string | null) => Promise<void>;
}

/**
 * CA-01, CA-03, CA-14: formulario de creación de tarea. Título obligatorio, fecha límite
 * opcional. Un título vacío no dispara el request — se explica por qué debajo del campo.
 */
export function TaskForm({ onCrear }: TaskFormProps) {
  const [titulo, setTitulo] = useState("");
  const [fechaLimite, setFechaLimite] = useState("");
  const [errorValidacion, setErrorValidacion] = useState<string | null>(null);
  const [errorServidor, setErrorServidor] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);

  async function manejarEnvio(evento: SubmitEvent<HTMLFormElement>) {
    evento.preventDefault();

    const tituloLimpio = titulo.trim();
    if (tituloLimpio === "") {
      setErrorValidacion("El título es obligatorio: no puede estar vacío.");
      return;
    }
    setErrorValidacion(null);
    setErrorServidor(null);
    setEnviando(true);
    try {
      await onCrear(tituloLimpio, fechaLimite === "" ? null : fechaLimite);
      setTitulo("");
      setFechaLimite("");
    } catch {
      setErrorServidor("No se pudo crear la tarea. Intentá de nuevo.");
    } finally {
      setEnviando(false);
    }
  }

  return (
    <form className="task-form" onSubmit={manejarEnvio}>
      <h2 className="section-title">Nueva tarea</h2>
      <div className="task-form-row">
        <label htmlFor="nueva-tarea-titulo">Título</label>
        <input
          id="nueva-tarea-titulo"
          type="text"
          value={titulo}
          onChange={(evento) => {
            setTitulo(evento.target.value);
            if (errorValidacion !== null) {
              setErrorValidacion(null);
            }
          }}
          placeholder="Título de la tarea"
        />
      </div>
      <div className="task-form-row">
        <label htmlFor="nueva-tarea-fecha">Fecha límite (opcional)</label>
        <input
          id="nueva-tarea-fecha"
          type="date"
          value={fechaLimite}
          onChange={(evento) => setFechaLimite(evento.target.value)}
        />
      </div>
      {errorValidacion !== null && <p className="field-error">{errorValidacion}</p>}
      {errorServidor !== null && <p className="field-error">{errorServidor}</p>}
      <button type="submit" disabled={enviando}>
        {enviando ? "Creando…" : "Crear tarea"}
      </button>
    </form>
  );
}
