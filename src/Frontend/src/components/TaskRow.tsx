import { useState } from "react";
import type { Tarea } from "../types";
import { dependenciasBloqueantes } from "../bloqueo";

interface TaskRowProps {
  tarea: Tarea;
  todasLasTareas: Tarea[];
  completando: boolean;
  errorCompletar?: string;
  onCompletar: (tarea: Tarea) => void;
  agregandoDependencia: boolean;
  errorDependencia?: string;
  onAgregarDependencia: (tareaId: string, dependenciaId: string) => void;
  quitandoDependenciaId: string | null;
  onQuitarDependencia: (tareaId: string, dependenciaId: string) => void;
}

/**
 * Una fila de la lista. T-09 (CA-02, CA-11): checkbox de completar y dependencias visibles.
 * T-11 (CA-05..CA-08, CA-12, CA-13): estado bloqueado visible antes de intentar, y error
 * consistente si igual se intenta. T-12 (CA-04, CA-09, CA-15): declarar/quitar dependencias.
 */
export function TaskRow({
  tarea,
  todasLasTareas,
  completando,
  errorCompletar,
  onCompletar,
  agregandoDependencia,
  errorDependencia,
  onAgregarDependencia,
  quitandoDependenciaId,
  onQuitarDependencia,
}: TaskRowProps) {
  const [dependenciaSeleccionada, setDependenciaSeleccionada] = useState("");

  const completada = tarea.estado === "Completada";
  const bloqueantes = completada ? [] : dependenciasBloqueantes(tarea, todasLasTareas);
  const bloqueada = bloqueantes.length > 0;

  const porId = new Map(todasLasTareas.map((t) => [t.id, t]));
  const dependenciasActuales = tarea.dependencias
    .map((id) => porId.get(id))
    .filter((t): t is Tarea => t !== undefined);

  const opcionesDependencia = todasLasTareas.filter(
    (t) => t.id !== tarea.id && !tarea.dependencias.includes(t.id),
  );

  const filaClase = [
    "task-row",
    bloqueada ? "task-row--blocked" : "",
    completada ? "task-row--completed" : "",
  ]
    .filter(Boolean)
    .join(" ");

  function manejarAgregar() {
    if (dependenciaSeleccionada === "") {
      return;
    }
    onAgregarDependencia(tarea.id, dependenciaSeleccionada);
  }

  return (
    <li className={filaClase}>
      <label className="task-row-label">
        <input
          type="checkbox"
          className="task-checkbox"
          checked={completada}
          disabled={completada || bloqueada || completando}
          onChange={() => {
            if (!completada && !bloqueada) {
              onCompletar(tarea);
            }
          }}
        />
        <span className="task-title">{tarea.titulo}</span>
        {tarea.fechaLimite !== null && <span className="task-deadline"> — vence {tarea.fechaLimite}</span>}
      </label>

      {bloqueada && (
        <p className="blocked-reason">
          Bloqueada por: {bloqueantes.map((b) => b.titulo).join(", ")}
        </p>
      )}

      {errorCompletar !== undefined && <p className="row-error">{errorCompletar}</p>}

      {dependenciasActuales.length > 0 && (
        <ul className="dependency-list">
          {dependenciasActuales.map((dep) => (
            <li key={dep.id} className="dependency-chip">
              <span>{dep.titulo}</span>
              <button
                type="button"
                className="dependency-remove"
                disabled={quitandoDependenciaId === dep.id}
                onClick={() => onQuitarDependencia(tarea.id, dep.id)}
              >
                {quitandoDependenciaId === dep.id ? "Quitando…" : "Quitar"}
              </button>
            </li>
          ))}
        </ul>
      )}

      {opcionesDependencia.length > 0 && (
        <div className="dependency-form">
          <select
            aria-label={`Elegir dependencia para ${tarea.titulo}`}
            value={dependenciaSeleccionada}
            onChange={(evento) => setDependenciaSeleccionada(evento.target.value)}
          >
            <option value="">Depende de…</option>
            {opcionesDependencia.map((opcion) => (
              <option key={opcion.id} value={opcion.id}>
                {opcion.titulo}
              </option>
            ))}
          </select>
          <button
            type="button"
            disabled={dependenciaSeleccionada === "" || agregandoDependencia}
            onClick={manejarAgregar}
          >
            {agregandoDependencia ? "Agregando…" : "Agregar dependencia"}
          </button>
        </div>
      )}

      {errorDependencia !== undefined && <p className="row-error">{errorDependencia}</p>}
    </li>
  );
}
