# Runtime: reducción semántica de efectos

## Responsabilidad

EffectReductionPipeline conecta un reporte exitoso de lifecycle con un reductor proporcionado por el juego o módulo. No interpreta IDs ni payloads y no introduce reglas de estadísticas, combate, energías o estados concretos.

El contrato IEffectReducer separa dos operaciones:

- ApplyInstantaneous: transforma el estado autoritativo base ante una solicitud instantánea. Recibe además una instantánea de los efectos persistentes activos exactamente en la posición de esa transición.
- EvaluatePersistent: calcula una proyección efectiva completa a partir del estado base actualizado y del conjunto final de efectos persistentes activos.

La proyección persistente se recalcula desde el estado base; no se acumulan modificadores sobre una proyección anterior ni se exige que cada efecto tenga una operación inversa. Esto evita que la retirada de un efecto requiera adivinar cómo deshacer una mutación anterior.

## Orden y reconstrucción del conjunto activo

El pipeline consume EffectLifecycleReport.Transitions, no concatena sus colecciones filtradas. Para conocer los efectos activos en cada transición instantánea:

1. Parte del snapshot final de efectos activos.
2. Recorre el registro ordenado hacia atrás: revierte Applied y restaura Removed.
3. Reproduce las transiciones hacia delante, actualizando el conjunto activo por InstanceId.
4. En cada Instantaneous, entrega al reducer una copia de solo lectura del conjunto activo en ese punto.
5. Comprueba que la reproducción termina exactamente en el snapshot final del reporte.
6. Evalúa una vez la proyección persistente sobre el conjunto final.

El conjunto se presenta en orden ascendente de InstanceId, que es el orden estable de creación dentro de una misma línea de snapshots. Los reportes inconsistentes se rechazan antes de publicar cualquier resultado.

Las transiciones Ignored no alteran el conjunto. Las transiciones Applied y Removed cambian el conjunto, pero no ejecutan reducers incrementales: la proyección persistente final se deriva del conjunto completo.

## Contrato de pureza e inmutabilidad

Los reducers deben ser:
- deterministas para las mismas entradas;
- puros y sin efectos externos;
- no mutantes respecto al estado base, payloads y snapshots recibidos;
- explícitos al fallar mediante Result<T>.

Los genéricos se pasan por referencia. Los snapshots de colecciones y las interfaces de solo lectura no garantizan deep immutability de los objetos que contienen. Los estados base/efectivos y todos los objetos alcanzables desde payloads deben ser valores profundamente inmutables o tratarse como inmutables durante la reducción. Se recomienda copy-on-write cuando un reducer necesite producir un nuevo estado.

El Runtime mantiene los estados intermedios localmente y solo devuelve el nuevo estado base y la proyección efectiva si todas las operaciones tienen éxito. Ante un error o excepción, devuelve la referencia exacta del estado base de entrada y no publica una proyección.

Esto es atomicidad de publicación bajo el contrato de pureza, no rollback de objetos mutables ni de efectos externos. El pipeline captura excepciones de reducers y las convierte en errores estables, pero no puede deshacer mutaciones que un reducer incumplidor haya realizado.

## Límites deliberados

- No existe una política universal de stacking adicional a la del lifecycle.
- No se presupone que los efectos persistentes sean modificadores de estadísticas.
- No se ejecutan ticks periódicos, daño en el tiempo, regeneración ni tareas programadas. Esos comportamientos requieren acciones explícitas o un módulo/scheduler posterior.
- No se persisten snapshots ni se ofrece replay/event sourcing.
- El pipeline no coordina todavía por sí solo la ejecución de acciones, el despacho de eventos y el lifecycle en una transacción global.

## Pruebas

Las pruebas cubren visibilidad temporal del conjunto activo para efectos instantáneos, reemplazo de un efecto persistente, fallo de una solicitud instantánea, fallo de la proyección persistente, cortocircuito cuando el lifecycle falla y conversión de excepciones del reducer.
