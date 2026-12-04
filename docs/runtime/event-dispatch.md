# Runtime: despacho determinista de eventos

## Responsabilidad

`EventDispatchPipeline<TContext,TEvent,TEffect>` consume un lote explícito de eventos y coordina sus handlers registrados. No depende de un bus global, un motor gráfico ni un modelo de eventos concreto.

Cada handler implementa:

- `CanHandle(context, event)`: filtro determinista para decidir si participa.
- `Handle(context, event)`: devuelve nuevos eventos e intenciones de efecto, o un error.

Los handlers se evalúan en el orden en que fueron registrados. Todos reciben la oportunidad de filtrar cada evento; solo se ejecuta `Handle` cuando `CanHandle` devuelve `true`. Se permiten registros repetidos si el juego necesita varios suscriptores con la misma implementación.

## Orden de entrega

1. El pipeline copia el lote inicial.
2. Procesa los eventos mediante una cola FIFO.
3. Para cada evento, evalúa los handlers en orden de registro.
4. Los eventos nuevos se añaden al final de la cola.
5. Los efectos se acumulan en el orden de handler y de emisión.

Por ello, todos los eventos iniciales pendientes se procesan antes de los eventos derivados que se hayan añadido después a la cola. La secuencia es determinista para el mismo lote, contexto, registro y handlers deterministas.

## Límites y errores

- Máximo predeterminado: 1.024 eventos programados por cascada (lote inicial + derivados).
- Máximo predeterminado: 10.000 evaluaciones de handlers.
- Máximo predeterminado: 10.000 intenciones de efecto.
- Techos duros configurables: 10.000 eventos, 100.000 evaluaciones y 100.000 intenciones de efecto.
- Los snapshots individuales de resultados de handler también están acotados.
- Se informan fallos de filtro, handler, límite de eventos y límite de invocaciones con códigos estables.
- `DispatchedEvents` conserva la traza hasta el punto del fallo.
- Si cualquier handler falla, `FollowUpEvents` y `Effects` quedan vacíos en el reporte.

Los límites se comprueban antes de ampliar la cola y antes de acumular outputs, por lo que también acotan el tamaño de la cascada pendiente. No se deduplican eventos: dos eventos iguales pueden ser legítimos.

## Pureza e inmutabilidad

Los handlers y sus filtros deben ser deterministas y no mutar el contexto, el evento recibido, objetos alcanzables desde esos valores, payloads de salida ni estado externo. Todos reciben el mismo contexto explícito de la llamada; el dispatcher no aplica cambios ni crea un contexto nuevo entre eventos. Deben devolver intenciones en vez de aplicar cambios directamente.

Los genéricos se pasan por referencia. Las interfaces de solo lectura y los snapshots de colecciones son superficiales: no congelan objetos anidados. Los juegos deben usar eventos/payloads inmutables o tratarlos como inmutables durante todo el dispatch y las etapas posteriores. El Runtime no puede imponer ni demostrar pureza para implementaciones arbitrarias.

El reporte solo publica outputs planificados cuando toda la cascada termina correctamente. Esto es una garantía de planificación, **no un rollback transaccional**: no revierte mutaciones externas que un handler haga incumpliendo el contrato.

## Composición manual con acciones y efectos

Una composición explícita puede ejecutar un árbol con `ActionExecutionPipeline`, comprobar su éxito y pasar sus eventos a `EventDispatchPipeline`. Las intenciones de efecto de acciones y eventos se combinan mediante una política explícita del cliente, se convierten a `EffectApplication` y se entregan a `EffectLifecyclePipeline`. Un reporte exitoso de lifecycle puede procesarse con `EffectReductionPipeline` para aplicar instantáneos y calcular la proyección persistente.

Lifecycle y reducción semántica **ya están implementados como pipelines independientes**. Sin embargo, el consumidor debe conectarlos manualmente: no hay todavía un coordinador global que defina el estado observado por cada fase, la propagación causal y el comportamiento de fallo de la cadena completa. El contexto del dispatch tampoco se actualiza automáticamente entre eventos.

## Fuera de alcance

- Coordinación global end-to-end de acciones, eventos, lifecycle y reducers.
- Rollback de estado externo o de handlers que incumplan el contrato de pureza.
- Persistencia, replay o event sourcing.
- Suscripciones dinámicas con altas/bajas durante la simulación.
- Concurrencia, prioridades o semántica de orden entre hilos.
- Bus global o scheduler ambiental.

Estas capacidades requieren contratos y pruebas propios antes de considerarse parte del Runtime.
