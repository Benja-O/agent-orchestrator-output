import type { ErrorResponseDto, Tarea } from "./types";

/**
 * The frontend and the API are two separate processes on two separate origins (see the
 * generated app's CLAUDE.md, section "Son dos procesos y dos orígenes"). The API doesn't
 * fix its own port — it takes whatever its host configuration gives it — so this can't be
 * hardcoded with certainty. `VITE_API_URL` lets it be overridden per environment; the
 * fallback is ASP.NET Core's default Kestrel binding when no explicit URL is configured.
 */
const API_BASE_URL = import.meta.env.VITE_API_URL ?? "http://localhost:5000";

/**
 * Every API call resolves to this instead of throwing. A rejected fetch (network failure)
 * and a 4xx response with an `ErrorResponse` body both collapse into the same shape, so
 * callers always have one place to handle "the operation did not succeed" — CA-06/CA-13.
 */
export type ApiResult<T> =
  | { ok: true; data: T }
  | { ok: false; mensaje: string; tareasQueBloquean: string[] };

async function leerError(response: Response): Promise<{ mensaje: string; tareasQueBloquean: string[] }> {
  try {
    const cuerpo = (await response.json()) as ErrorResponseDto;
    return {
      mensaje: cuerpo.mensaje ?? `El servidor respondió con un error (${response.status}).`,
      tareasQueBloquean: cuerpo.tareasQueBloquean ?? [],
    };
  } catch {
    return {
      mensaje: `El servidor respondió con un error (${response.status}).`,
      tareasQueBloquean: [],
    };
  }
}

async function solicitar<T>(input: string, init?: RequestInit, esperarCuerpo = true): Promise<ApiResult<T>> {
  let response: Response;
  try {
    response = await fetch(`${API_BASE_URL}${input}`, init);
  } catch {
    return {
      ok: false,
      mensaje: "No se pudo conectar con el servidor. Intentá de nuevo.",
      tareasQueBloquean: [],
    };
  }

  if (!response.ok) {
    const error = await leerError(response);
    return { ok: false, ...error };
  }

  if (!esperarCuerpo) {
    return { ok: true, data: undefined as T };
  }

  const data = (await response.json()) as T;
  return { ok: true, data };
}

/** CA-02: listar todas las tareas con sus dependencias. */
export function listarTareas(): Promise<ApiResult<Tarea[]>> {
  return solicitar<Tarea[]>("/api/tareas");
}

/** CA-01, CA-03, CA-14: crear una tarea nueva. */
export function crearTarea(titulo: string, fechaLimite: string | null): Promise<ApiResult<Tarea>> {
  return solicitar<Tarea>("/api/tareas", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ titulo, fechaLimite }),
  });
}

/** CA-05, CA-06, CA-07, CA-08: intentar completar una tarea. */
export function completarTarea(id: string): Promise<ApiResult<void>> {
  return solicitar<void>(`/api/tareas/${id}/completar`, { method: "POST" }, false);
}

/** CA-04, CA-09, CA-15: declarar que una tarea depende de otra. */
export function declararDependencia(id: string, dependenciaId: string): Promise<ApiResult<void>> {
  return solicitar<void>(
    `/api/tareas/${id}/dependencias`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ dependenciaId }),
    },
    false,
  );
}

/** CA-04: quitar una dependencia declarada previamente. */
export function quitarDependencia(id: string, dependenciaId: string): Promise<ApiResult<void>> {
  return solicitar<void>(`/api/tareas/${id}/dependencias/${dependenciaId}`, { method: "DELETE" }, false);
}
