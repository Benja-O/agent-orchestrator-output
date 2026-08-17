/**
 * Shapes mirrored from the API's DTOs (`src/Api/Dtos`). ASP.NET Core's default JSON
 * options serialize with camelCase property names, so these fields are the camelCase
 * counterparts of `TareaDto` / `ErrorResponse`.
 */

export type EstadoTarea = "Pendiente" | "Completada";

/** Mirrors `Api.Dtos.TareaDto`. */
export interface Tarea {
  id: string;
  titulo: string;
  estado: EstadoTarea;
  fechaLimite: string | null;
  /** IDs of the tasks this task depends on (its prerequisites). */
  dependencias: string[];
}

/** Mirrors `Api.Dtos.ErrorResponse`. */
export interface ErrorResponseDto {
  mensaje: string;
  tareasQueBloquean: string[];
}
