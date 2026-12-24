# Runtime: ciclo de vida de efectos

## Responsabilidad y límite

EffectLifecyclePipeline gestiona metadatos de instancias persistentes y planifica transiciones de ciclo de vida. Los identificadores y payloads pertenecen al juego o módulo; Runtime no interpreta sus nombres ni su semántica.

Esta etapa separa la planificación del lifecycle de la aplicación semántica. Los efectos instantáneos se representan como transiciones puntuales; los persistentes quedan registrados en un snapshot. La aplicación al estado del juego se realiza mediante EffectReductionPipeline e IEffectReducer, documentados en reducción semántica de efectos. No se asume que todos los efectos sean modificadores de estadísticas.

## Modelo

Cada solicitud contiene:
- objetivo;
- fuente responsable;
- identificador/tipo de efecto;
- payload opaco;
- lifetime;
- política de stacking.

Los IDs son tipos genéricos suministrados por el cliente. El Runtime asigna un InstanceId secuencial, determinista y único dentro de una misma línea de snapshots. No es un ID global entre simulaciones o ramas divergentes.

### Lifetime

- Instantaneous: se devuelve como transición puntual; nunca se añade al estado activo.
- Permanent: se conserva hasta que una operación explícita lo retire.
- Timed: requiere duración estrictamente positiva y calcula ExpiresAt = now + duration.

Un efecto temporizado expira cuando ExpiresAt <= now. Advance elimina los vencidos. Apply también expira primero el estado en el instante recibido, antes de evaluar stacking.

### Stacking inicial

La clave de coincidencia es el par (TargetId, EffectId); SourceId no forma parte de la clave.

- AllowMultiple: conserva instancias independientes.
- IgnoreNew: mantiene las coincidencias existentes y descarta la nueva solicitud.
- ReplaceExisting: retira todas las coincidencias y registra una instancia nueva.

No se implementan todavía suma de intensidad, máximo de stacks, refresh de duración, prioridades, inmunidades ni reglas de stacking por fuente. Esas políticas requieren casos de uso y contratos específicos, no deben inferirse universalmente.

### Retirada por fuente

RemoveBySource(sourceId) retira todas las instancias activas cuya fuente coincide. Esto permite a un juego retirar los efectos originados por una entidad que abandona el mundo sin introducir conceptos como muerte, cementerio, equipamiento o zona de descanso en Runtime.

## Inmutabilidad, límites y fallos

Los estados y colecciones expuestos son snapshots estructurales de solo lectura. Los payloads se conservan por referencia; el Runtime no hace deep clone ni puede inferir si un tipo genérico es inmutable. Los clientes deben suministrar payloads profundamente inmutables o tratarlos como inmutables mientras cualquier snapshot activo pueda referenciarlos. Un `record` con una lista mutable o un `IReadOnlyList` que envuelva objetos mutables no es automáticamente profundamente inmutable.

Los handlers de acciones/eventos que producen estas solicitudes tampoco deben mutar payloads, contexto, eventos ni estado externo. Las mutaciones de dominio se expresan como intenciones y se aplican en una etapa controlada.

Límites predeterminados: 10.000 aplicaciones por lote y 10.000 efectos activos. Techos duros: 100.000 para cada límite.

Si un lote excede límites, un instante de expiración desborda el reloj o no se puede asignar otro InstanceId, el reporte de fallo devuelve exactamente el estado de entrada y no publica efectos aplicados, retirados ni instantáneos planificados. Esta es una garantía de planificación sobre snapshots; no es rollback de objetos externos ni de mutaciones que el cliente realice fuera del pipeline.

## Composición

La etapa de eventos devuelve intenciones de efecto. El cliente puede pasarlas al pipeline de lifecycle con el instante lógico actual. Después, EffectReductionPipeline procesa el reporte exitoso: aplica las solicitudes instantáneas en orden causal y calcula la proyección persistente final.

Estas etapas se pueden componer manualmente, pero la coordinación global de acciones, eventos, lifecycle y reducers sigue pendiente. No se incorpora un scheduler global, bus ambiental, concurrencia, persistencia, replay ni event sourcing.

## Registro ordenado de transiciones

Cada reporte expone Transitions, una secuencia canónica con índices desde cero que conserva el orden lógico de la operación. Los tipos son Applied, Instantaneous, Ignored y Removed. Las operaciones de aplicación registran primero las expiraciones existentes, y después cada resultado en el orden de las solicitudes; una sustitución registra la retirada antes de la nueva aplicación. Advance y RemoveBySource registran las retiradas en el orden del snapshot de entrada.

Las colecciones AppliedEffects, InstantaneousEffects, IgnoredApplications y RemovedEffects se mantienen como vistas filtradas de conveniencia. Los reducers deben consumir el registro ordenado, no reconstruir el orden combinando las colecciones. Un lote fallido publica un registro de transiciones vacío junto con el snapshot original.
