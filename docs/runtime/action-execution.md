# Runtime: ejecución de acciones

## Componentes

- `ActionInvocation<TContext>`: ID de acción y contexto explícito, retenido por referencia.
- `ActionRegistration<TContext,TEvent,TEffect>`: une una definición Core con un handler.
- `IActionHandler<TContext,TEvent,TEffect>`: planifica outputs a partir del contexto.
- `ActionHandlerResult`: snapshots acotados de postacciones, eventos e intenciones de efecto, o un error.
- `ActionExecutionPipeline`: valida precondiciones y recorre el árbol de acciones.
- `ActionExecutionLimits`: límites de profundidad, invocaciones y outputs por handler/árbol.
- `ActionExecutionReport`: traza de intentos, outputs o fallo.

## Orden y anidamiento

El pipeline ejecuta profundidad primero. Primero acumula los eventos/efectos del handler padre y después recorre sus postacciones en el orden declarado. Cada postacción puede devolver varias postacciones propias dentro de los límites configurados.

Un mismo ActionId puede aparecer en dos ramas hermanas. Se considera ciclo si vuelve a aparecer en la ruta activa de ancestros.

## Límites de seguridad

- Profundidad de la raíz: 0; máximo configurable: 64.
- Máximo de invocaciones configurable: 10.000.
- Máximo predeterminado por handler: 256 postacciones, 1.024 eventos y 1.024 efectos.
- Máximo predeterminado por árbol: 10.000 postacciones programadas, 10.000 eventos y 10.000 efectos.
- Cada colección de `ActionHandlerResult.Success` se materializa con un techo duro de 10.000 elementos. La enumeración se detiene al detectar el elemento que excedería ese techo; no se consume una secuencia infinita completa.
- Techos configurables por handler: 10.000 elementos por colección.
- Techos configurables por árbol: 10.000 postacciones programadas, 100.000 eventos y 100.000 efectos.
- Los límites configurados por árbol se validan antes de acumular outputs. Una postacción que exceda el límite total falla antes de invocar sus hijos.
- Las entradas nulas se rechazan. Los límites inválidos se rechazan al construir la configuración.
- Una acción no registrada falla; las precondiciones se validan antes de llamar al handler.
- Los fallos de precondición/handler, los excesos de límites y las excepciones se convierten en errores estables.
- Si cualquier nodo falla, los eventos y efectos acumulados no se publican en el reporte. La traza de acciones intentadas se conserva para diagnóstico.

El límite duro de materialización protege incluso antes de que el pipeline pueda comprobar los límites configurables más bajos. El handler todavía puede asignar objetos antes de construir el resultado; el Runtime no controla asignaciones internas del cliente.

## Contrato de pureza e inmutabilidad

Los handlers deben ser deterministas y no mutar el contexto, los objetos alcanzables desde el contexto, los payloads de salida ni estado externo. Deben describir los cambios deseados como eventos e intenciones de efecto. No deben realizar I/O ni modificar servicios externos durante la planificación.

Los tipos genéricos se pasan o conservan por referencia. `IReadOnlyList`, `Array.AsReadOnly`, `record` y snapshots de contenedores proporcionan protección estructural superficial, no inmutabilidad profunda. Los juegos deben preferir valores inmutables, colecciones inmutables o contextos copy-on-write; de lo contrario, todos los consumidores deben tratar el grafo de objetos como inmutable durante la planificación y reducción.

Ejemplo de contexto copy-on-write: una postacción puede recibir `context with { Value = context.Value + 1 }` sin alterar el contexto padre. El framework no puede demostrar que un handler arbitrario sea puro ni impedir que una implementación incorrecta mute objetos compartidos.

La publicación de outputs solo al terminar correctamente el árbol es **atomicidad de publicación**, no rollback transaccional. Si un handler muta estado externo antes de fallar, el Runtime no puede deshacer esa mutación.

La prueba `FailedActionTreeDoesNotRollbackMutationOfSharedContext` conserva deliberadamente una mutación en un contexto mutable aunque una postacción falle y los outputs queden vacíos. Es una prueba del límite de la garantía, no un patrón de handler permitido: ese handler incumple el contrato de pureza.

## Composición manual con otros pipelines

No existe todavía un coordinador global. El consumidor puede componer explícitamente:

1. Ejecutar `ActionExecutionPipeline` y comprobar `ActionExecutionReport.IsSuccess`.
2. Pasar los eventos publicados a `EventDispatchPipeline` con el contexto elegido explícitamente.
3. Combinar las intenciones de efecto de ambas etapas según una política del cliente.
4. Convertirlas a `EffectApplication` y ejecutar `EffectLifecyclePipeline` con el instante lógico actual.
5. Entregar el reporte exitoso de lifecycle a `EffectReductionPipeline` y publicar el nuevo estado base/proyección solo bajo el contrato de reducers puros.

Ninguna fase actualiza automáticamente el contexto de la siguiente. El orden y la política de fallo de esta composición siguen siendo responsabilidad del cliente hasta que exista un coordinador probado.

## Pruebas

Las pruebas cubren orden depth-first, postacciones múltiples/anidadas, ciclos por ruta de ancestros, repetición entre ramas hermanas, profundidad/invocaciones, límites por handler y por árbol, enumeración acotada de outputs, entradas nulas, fallo de subárbol, excepciones y uso de contextos inmutables copy-on-write.
