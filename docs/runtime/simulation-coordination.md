# Runtime: contrato de coordinación de simulación

## Estado

Diseño propuesto; **no implementado**. Este documento fija el contrato que debe validarse antes de añadir un coordinador al código.

## Objetivo y no objetivos

El coordinador será un orquestador explícito de una sola operación de simulación. Conectará los pipelines existentes sin introducir un bus global, concurrencia, scheduler, persistencia, replay ni event sourcing. No convierte los pipelines en una transacción ACID y no revierte efectos externos.

No define reglas de dominio, semántica de payloads, prioridades universales, política de stacking adicional ni actualización implícita de entidades.

## Entrada conceptual

Una operación recibe explícitamente:
- contexto de planificación genérico;
- acción raíz y registro/configuración de acciones;
- registro de handlers de eventos;
- snapshot de efectos persistentes activos;
- instante lógico now;
- estado base autoritativo;
- reducer de efectos y límites de coordinación.

Los registros, contexto, eventos, payloads, estado y snapshots genéricos se consideran profundamente inmutables durante toda la operación. El coordinador no clona genéricos ni puede impedir mutaciones arbitrarias. Los clientes deben usar valores inmutables o copy-on-write.

## Fases y visibilidad

1. **Validación de entrada.** Valida referencias, límites, instante y compatibilidad de snapshots. No ejecuta handlers ni modifica estado.
2. **Planificación de acciones.** Ejecuta el árbol depth-first. Los handlers observan el contexto de entrada de la operación; las postacciones reciben el contexto explícito que ya define el contrato de acciones. Los outputs solo se aceptan si el árbol completo tiene éxito.
3. **Despacho de eventos.** El lote inicial del dispatcher se forma con los eventos de acciones. El dispatcher procesa FIFO y los eventos derivados se anexan al final. Todos los handlers observan el contexto de dispatch suministrado; no reciben automáticamente un estado actualizado por reducers.
4. **Consolidación de intenciones.** Concatena efectos de acciones en su orden de publicación, seguidos por efectos del dispatch en orden FIFO de evento, registro de handler y emisión. No deduplica ni reordena.
5. **Lifecycle.** Aplica una sola vez el lote consolidado al snapshot de efectos de entrada en now. Las expiraciones, stacking y transiciones siguen las reglas existentes del lifecycle.
6. **Reducción.** Consume únicamente el reporte exitoso de lifecycle y el estado base de entrada. Los instantáneos se procesan en el orden causal del registro de transiciones; la proyección persistente se calcula desde el nuevo estado base y el snapshot activo final.
7. **Publicación.** Solo después del éxito de todas las fases se devuelve un resultado completo que contiene el nuevo estado base, la proyección efectiva, snapshot final de efectos y trazas/reportes de diagnóstico.

## Orden causal y límite semántico

La operación es una planificación por fases, no una simulación iterativa de ida y vuelta. Los handlers de eventos no observan el resultado de reducers instantáneos producidos por efectos previos del mismo tick. Los efectos de acciones y eventos se consolidan y aplican juntos después del despacho. Por tanto, un evento que necesite observar una modificación debe recibir esa información en un contexto inmutable construido por el cliente antes de iniciar la operación, o el caso requiere una futura API de fases/continuaciones explícita; no se debe fingir que el coordinador actualiza automáticamente el contexto.

Los eventos derivados se procesan antes de lifecycle/reducción porque el dispatcher drena su cola FIFO antes de devolver. No se intercalan dispatch y aplicación de efectos.

## Fallos y garantías

- La primera fase fallida detiene la operación; las siguientes no se ejecutan.
- El resultado coordinado no publica estado base, proyección ni snapshot de efectos nuevos si cualquier fase falla.
- Se conserva un reporte de diagnóstico que identifica fase y error; no se presentan outputs previos como estado confirmado.
- El estado de entrada se devuelve/referencia sin modificación por el coordinador.
- Esto es **atomicidad de publicación del resultado**, no rollback. Si un handler, filtro o reducer incumple el contrato y muta objetos compartidos, servicios externos, archivos, red o bases de datos, el coordinador no puede deshacerlo.
- Las escrituras externas quedan fuera de la operación. Un cliente que requiera persistencia debe publicar después del éxito mediante su propio límite transaccional y definir idempotencia/reintentos por separado.
- El reloj es suministrado por el cliente; el coordinador no avanza tiempo automáticamente.

## Límites agregados

Los límites de cada pipeline siguen vigentes. Además, la implementación deberá validar presupuestos agregados para la operación completa: invocaciones de acciones, postacciones programadas, eventos procesados/derivados, evaluaciones de handlers, intenciones de efecto, transiciones y reducers invocados. Un mismo output no podrá eludir el presupuesto por atravesar más de una fase. Cada presupuesto tendrá valor configurable, validación de configuración y techo duro documentado. Los contadores se incrementarán antes de encolar, acumular o invocar.

La API deberá evitar enumeraciones diferidas sin límite y entradas iniciales masivas: aceptar snapshots ya acotados o enumerar con límite duro antes de comenzar cualquier handler.

## Contratos de pureza

- Action handlers, event filters, event handlers y reducers son deterministas para las mismas entradas.
- No realizan I/O ni mutan contexto, eventos, payloads, estado base, snapshots ni estado externo.
- Devuelven intenciones/resultados; reducers producen nuevos estados.
- IReadOnlyList, record, arrays readonly y wrappers no prueban inmutabilidad profunda.
- El contrato es una obligación verificable mediante pruebas de cliente y revisión; no una garantía de sandbox del framework.

## Pruebas de aceptación antes de implementar

1. Éxito completo: orden de fases y publicación de todos los outputs.
2. Fallo en cada fase: ninguna fase posterior se ejecuta y no hay resultado coordinado publicado.
3. Acción produce varios eventos; dispatch FIFO produce eventos derivados; se conserva el orden.
4. Efectos de acciones preceden efectos de eventos en la consolidación.
5. Instantáneos observan el snapshot persistente correcto en cada transición.
6. Reducer falla después de varias operaciones: estado de entrada intacto bajo reducer puro y sin proyección publicada.
7. Presupuesto agregado excedido entre fases, no solo dentro de una fase.
8. Contexto/evento/payload inmutable o copy-on-write compartido por todas las fases.
9. Handler mutante de prueba demuestra el límite: el framework no revierte mutación externa y la prueba documenta por qué tal handler viola el contrato.
10. now se usa exactamente como se suministró; no hay avance implícito del reloj.

## Decisiones todavía abiertas

- Si los eventos externos iniciales forman parte de la primera API o solo se admiten eventos generados por acciones.
- Forma del resultado de diagnóstico y si conserva reportes internos completos o solo resúmenes acotados.
- Presupuestos agregados concretos y relación con los límites locales existentes.
- Política de publicación/persistencia del cliente después del éxito.

No implementar hasta cerrar estas decisiones con pruebas de contrato.