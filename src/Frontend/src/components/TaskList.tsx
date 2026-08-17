import type { Tarea } from "../types";
import { TaskRow } from "./TaskRow";

interface TaskListProps {
  tareas: Tarea[];
  completandoIds: Set<string>;
  erroresCompletar: Record<string, string>;
  onCompletar: (tarea: Tarea) => void;
  agregandoDependenciaIds: Set<string>;
  erroresDependencia: Record<string, string>;
  onAgregarDependencia: (tareaId: string, dependenciaId: string) => void;
  quitandoDependencia: { tareaId: string; dependenciaId: string } | null;
  onQuitarDependencia: (tareaId: string, dependenciaId: string) => void;
}

/** T-09 (CA-02, CA-11): lista de tareas con sus dependencias y control de completar. */
export function TaskList({
  tareas,
  completandoIds,
  erroresCompletar,
  onCompletar,
  agregandoDependenciaIds,
  erroresDependencia,
  onAgregarDependencia,
  quitandoDependencia,
  onQuitarDependencia,
}: TaskListProps) {
  if (tareas.length === 0) {
    return <p className="empty-state">Todavía no hay tareas. Creá la primera con el formulario de arriba.</p>;
  }

  return (
    <ul className="task-list">
      {tareas.map((tarea) => (
        <TaskRow
          key={tarea.id}
          tarea={tarea}
          todasLasTareas={tareas}
          completando={completandoIds.has(tarea.id)}
          errorCompletar={erroresCompletar[tarea.id]}
          onCompletar={onCompletar}
          agregandoDependencia={agregandoDependenciaIds.has(tarea.id)}
          errorDependencia={erroresDependencia[tarea.id]}
          onAgregarDependencia={onAgregarDependencia}
          quitandoDependenciaId={
            quitandoDependencia !== null && quitandoDependencia.tareaId === tarea.id
              ? quitandoDependencia.dependenciaId
              : null
          }
          onQuitarDependencia={onQuitarDependencia}
        />
      ))}
    </ul>
  );
}
