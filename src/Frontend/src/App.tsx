import { useCallback, useEffect, useState } from "react";
import type { Tarea } from "./types";
import { completarTarea, crearTarea, declararDependencia, listarTareas, quitarDependencia } from "./api";
import { TaskForm } from "./components/TaskForm";
import { TaskList } from "./components/TaskList";

export function App() {
  const [tareas, setTareas] = useState<Tarea[]>([]);
  const [cargando, setCargando] = useState(true);
  const [errorLista, setErrorLista] = useState<string | null>(null);

  const [completandoIds, setCompletandoIds] = useState<Set<string>>(new Set());
  const [erroresCompletar, setErroresCompletar] = useState<Record<string, string>>({});

  const [agregandoDependenciaIds, setAgregandoDependenciaIds] = useState<Set<string>>(new Set());
  const [erroresDependencia, setErroresDependencia] = useState<Record<string, string>>({});
  const [quitandoDependencia, setQuitandoDependencia] = useState<{ tareaId: string; dependenciaId: string } | null>(
    null,
  );

  const refrescar = useCallback(async () => {
    const resultado = await listarTareas();
    if (resultado.ok) {
      setTareas(resultado.data);
      setErrorLista(null);
    } else {
      setErrorLista(resultado.mensaje);
    }
    setCargando(false);
  }, []);

  useEffect(() => {
    void refrescar();
  }, [refrescar]);

  // CA-01, CA-03, CA-14: crear tarea y reflejarla en la lista sin recargar la página.
  async function manejarCrear(titulo: string, fechaLimite: string | null) {
    const resultado = await crearTarea(titulo, fechaLimite);
    if (!resultado.ok) {
      throw new Error(resultado.mensaje);
    }
    await refrescar();
  }

  // CA-05, CA-06, CA-07, CA-13: intentar completar, y dejar la lista consistente pase lo que pase.
  async function manejarCompletar(tarea: Tarea) {
    setCompletandoIds((prev) => new Set(prev).add(tarea.id));
    setErroresCompletar((prev) => {
      const siguiente = { ...prev };
      delete siguiente[tarea.id];
      return siguiente;
    });

    const resultado = await completarTarea(tarea.id);

    if (!resultado.ok) {
      setErroresCompletar((prev) => ({ ...prev, [tarea.id]: resultado.mensaje }));
    }

    setCompletandoIds((prev) => {
      const siguiente = new Set(prev);
      siguiente.delete(tarea.id);
      return siguiente;
    });

    // Se resincroniza con el servidor tanto en éxito como en error: el checkbox nunca
    // quedó marcado localmente sin confirmación, así que no hay fila fantasma que revertir.
    await refrescar();
  }

  // CA-04, CA-09, CA-15: declarar una dependencia, mostrando el rechazo (p. ej. un ciclo) sin
  // dejar el grafo a medio actualizar.
  async function manejarAgregarDependencia(tareaId: string, dependenciaId: string) {
    setAgregandoDependenciaIds((prev) => new Set(prev).add(tareaId));
    setErroresDependencia((prev) => {
      const siguiente = { ...prev };
      delete siguiente[tareaId];
      return siguiente;
    });

    const resultado = await declararDependencia(tareaId, dependenciaId);

    if (!resultado.ok) {
      setErroresDependencia((prev) => ({ ...prev, [tareaId]: resultado.mensaje }));
    }

    setAgregandoDependenciaIds((prev) => {
      const siguiente = new Set(prev);
      siguiente.delete(tareaId);
      return siguiente;
    });

    await refrescar();
  }

  // CA-04: quitar una dependencia declarada previamente.
  async function manejarQuitarDependencia(tareaId: string, dependenciaId: string) {
    setQuitandoDependencia({ tareaId, dependenciaId });
    setErroresDependencia((prev) => {
      const siguiente = { ...prev };
      delete siguiente[tareaId];
      return siguiente;
    });

    const resultado = await quitarDependencia(tareaId, dependenciaId);

    if (!resultado.ok) {
      setErroresDependencia((prev) => ({ ...prev, [tareaId]: resultado.mensaje }));
    }

    setQuitandoDependencia(null);
    await refrescar();
  }

  return (
    <div className="app-container">
      <h1 className="app-title">Gestor de tareas</h1>

      <TaskForm onCrear={manejarCrear} />

      <h2 className="section-title">Tareas</h2>

      {cargando && <p className="empty-state">Cargando tareas…</p>}

      {errorLista !== null && !cargando && <p className="field-error">{errorLista}</p>}

      {!cargando && errorLista === null && (
        <TaskList
          tareas={tareas}
          completandoIds={completandoIds}
          erroresCompletar={erroresCompletar}
          onCompletar={manejarCompletar}
          agregandoDependenciaIds={agregandoDependenciaIds}
          erroresDependencia={erroresDependencia}
          onAgregarDependencia={manejarAgregarDependencia}
          quitandoDependencia={quitandoDependencia}
          onQuitarDependencia={manejarQuitarDependencia}
        />
      )}
    </div>
  );
}
