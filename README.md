# Gestor de tareas — aplicación generada

> **Nadie escribió este código.** Lo produjo un orquestador de agentes a partir de una
> especificación en markdown, en una sola corrida de 21 minutos y 41 segundos, el 17 de agosto de
> 2026. **Este README es el único archivo del repositorio escrito a mano** — y existe justamente para
> decir eso.
>
> El orquestador que lo produjo, que es el trabajo que vale la pena mirar, está en
> **https://github.com/Benja-O/agent-orchestrator**

---

## Qué es

Un gestor de tareas con dependencias: .NET 10 en el backend, React + TypeScript en el frontend, con
una regla de negocio que no es trivial de sostener a través de tres capas.

**RN-01 — una tarea no se puede completar mientras alguno de sus prerrequisitos siga pendiente.**

Esa regla entró como una frase en [`spec.md`](spec.md). Nunca se escribió a mano en C# ni en
TypeScript. Sobrevivió tres fronteras entre agentes que no vieron el trabajo del otro:

| Capa | Qué hizo con RN-01 | Escrito por |
|---|---|---|
| `src/Domain` | La implementó como comportamiento del agregado | Agente de dominio |
| `src/Api` | La tradujo a un rechazo HTTP que **nombra el prerrequisito que bloquea** | Agente de API |
| `src/Frontend` | La mostró como un checkbox deshabilitado con el motivo visible | Agente de frontend |

## Correrlo

Requiere .NET 10 SDK y Node.

```bash
# 1. La API (necesita Development explícito, o arranca sin CORS y la pantalla queda vacía)
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Api      # http://localhost:5000

# 2. El frontend, en otra terminal
cd src/Frontend && npm install && npm run dev                        # http://localhost:5173
```

En PowerShell, el paso 1 es `$env:ASPNETCORE_ENVIRONMENT = "Development"; dotnet run --project src/Api`.

**Para ver la regla de negocio funcionando:** creá dos tareas, declará que la segunda depende de la
primera, y mirá cómo la segunda queda bloqueada hasta que completes la primera.

Dos cosas que sorprenden y son correctas:

- **El desplegable «Depende de…» no aparece hasta que existan dos tareas.** No hay de qué depender.
- **Una tarea completada no se puede reabrir.** Está deliberadamente fuera del alcance del spec, con
  la razón escrita: reabrir una tarea con dependientes ya completados abriría un hueco en RN-01. La
  persistencia es EF Core InMemory, así que reiniciar el proceso de la API vuelve todo a cero.

## Qué escribió cada quién

La distinción importa más que el código, así que acá está explícita:

| Ruta | Origen |
|---|---|
| `src/Domain/**`, `src/Api/**`, `src/Frontend/src/**` | **Escrito por agentes.** Es la salida del pipeline |
| `App.slnx`, `*.csproj`, `package.json`, `tsconfig.json`, `vite.config.ts` | **Esqueleto, escrito por el orquestador.** Es aparato de medición, no producto: si un `.csproj` sale mal, el gate analiza un subconjunto del código y el resto *parece* limpio |
| `CLAUDE.md`, `.claude/**`, `.mcp.json` | **Plomería del orquestador.** Las definiciones de los cuatro subagentes, el hook que le impide a cada uno escribir fuera de su capa, y la declaración del servidor MCP que les da las consultas de LSP |
| `spec.md` | **La entrada.** Copiada al workspace por el orquestador |
| `README.md` | **Lo único escrito por una persona.** Este archivo |

Vale abrir [`.claude/agents/`](.claude/agents/) aunque no interese el código generado: son las cuatro
definiciones de subagente con sus reglas, y varias de esas reglas están escritas en respuesta a un
fallo real y concreto de una corrida anterior.

## Lo que esta corrida encontró, y que no se ve en el resultado

El código de este repo compila y funciona, así que no muestra lo más interesante: **cómo llegó a
estar bien.** Esa corrida no salió limpia de una.

El agente de API escribió, en su primer intento, una entidad que compilaba perfecto y que Entity
Framework Core no podía construir. El gate de compilación no tenía nada que decir —el C# era
válido— y la aplicación **no arrancaba**. El nodo de runtime del orquestador lo detectó, se lo
devolvió al agente como un diagnóstico más, y el segundo intento lo corrigió.

El log completo de esa corrida está versionado en el repo del orquestador, en
[`docs/evidence/run-20260817-165902.jsonl`](https://github.com/Benja-O/agent-orchestrator/blob/master/docs/evidence/run-20260817-165902.jsonl).

## Este repositorio no se mantiene

Es la salida de una corrida fechada, no un proyecto vivo. El orquestador borra y regenera su
directorio de salida de cero en cada ejecución; este repo es una copia inmutable de una de ellas.
Un bug acá se arregla en el orquestador y se vuelve a generar — nunca editando estos archivos a mano.
