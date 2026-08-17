import type { Tarea } from "./types";

/**
 * CA-12: qué tareas están bloqueando a `tarea`, para mostrar el motivo sin que el usuario
 * tenga que intentar completarla primero.
 *
 * Esto no reimplementa RN-01: no decide si la tarea *puede* completarse (esa decisión la
 * toma el dominio, y la API la hace cumplir aunque esta lectura esté desactualizada — de
 * ahí que CA-13 siga haciendo falta). Es una lectura de presentación sobre datos que la
 * propia API ya devolvió: el estado de cada dependencia, tal como vino en la lista.
 */
export function dependenciasBloqueantes(tarea: Tarea, todasLasTareas: Tarea[]): Tarea[] {
  const porId = new Map(todasLasTareas.map((t) => [t.id, t]));
  const bloqueantes: Tarea[] = [];
  for (const dependenciaId of tarea.dependencias) {
    const dependencia = porId.get(dependenciaId);
    if (dependencia !== undefined && dependencia.estado === "Pendiente") {
      bloqueantes.push(dependencia);
    }
  }
  return bloqueantes;
}
