# Runtime: contrato de coordinación de simulación

## Estado

Diseño propuesto; **el coordinador end-to-end no está implementado**. La primera pieza de código de este contrato ya existe: `SimulationCoordinatorLimits` valida los presupuestos agregados de una operación y sus techos duros. No ejecuta pipelines, no cuenta trabajo en tiempo real y no publica estado.

## Objetivo y no objetivos

El coordinador será un orquestador explícito de una sola operación de simulación. Conectará los pipelines existentes sin introducir un bus global, concurrencia, scheduler, persistencia, replay ni event sourcing. No convierte los pipelines en una transacción ACID y no revierte efectos externos.

No define reglas de dominio, semántica de payloads, prioridades universales, política de stacking adicional ni actualización implícita de entidades.

## Entrada conceptual de la primera versión

Una operación recibe explícitamente:
- contexto de planificación genérico;
- acción raíz y registro/configuración de acciones;
- registro de handlers de eventos;
- snapshot de efectos persistentes activos;
- instante lógico `now`;
- estado base autoritativo;
- reducer de efectos y límites de coordinación.

**No se aceptan eventos externos iniciales en la primera versión.** Los eventos iniciales deben proceder del árbol de acciones. Esta restricción mantiene un único origen causal y evita introducir un segundo mecanismo de entrada que necesite reglas propias de orden, autorización y diagnóstico. Si un cliente necesita iniciar la operación por un hecho externo, lo representará mediante una acción raíz explícita. Esta decisión podrá revisarse cuando exista un caso real que no pueda modelarse así.

Los registros, contexto, eventos, payloads, estado y snapshots genéricos se consideran profundamente inmutables durante toda la operación. El coordinador no clona genéricos ni puede impedir mutaciones arbitrarias. Los clientes deben usar valores inmutables o copy-on-write.

## Fases y visibilidad

1. **Validación de entrada.** Valida referencias, límites, instante y compatibilidad de snapshots. No ejecuta handlers ni modifica estado.
2. **Planificación de acciones.** Ejecuta el árbol depth-first. Los handlers observan el contexto de entrada de la operación; las postacciones reciben el contexto explícito que ya define el contrato de acciones. Los outputs solo se aceptan si el árbol completo tiene éxito.
3. **Despacho de eventos.** El lote inicial del dispatcher se forma con los eventos de acciones. El dispatcher procesa FIFO y los eventos derivados se anexan al final. Todos los handlers observan el contexto de dispatch suministrado; no reciben automáticamente un estado actualizado por reducers.
4. **Consolidación de intenciones.** Concatena efectos de acciones en su orden de publicación, seguidos por efectos del dispatch en orden FIFO de evento, registro de handler y emisión. No deduplica ni reordena.
5. **Lifecycle.** Aplica una sola vez el lote consolidado al snapshot de efectos de entrada en `now`. Las expiraciones, stacking y transiciones siguen las reglas existentes del lifecycle.
6. **Reducción.** Consume únicamente el reporte exitoso de lifecycle y el estado base de entrada. Los instantáneos se procesan en el orden causal del registro de transiciones; la proyección persistente se calcula desde el nuevo estado base y el snapshot activo final.
7. **Publicación.** Solo después del éxito de todas las fases se devuelve un resultado completo que contiene el nuevo estado base, la proyección efectiva, snapshot final de efectos y trazas/reportes de diagnóstico.

## Orden causal y límite semántico

La operación es una planificación por fases, no una simulación iterativa de ida y vuelta. Los handlers de eventos no observan el resultado de reducers instantáneos producidos por efectos previos del mismo tick. Los efectos de acciones y eventos se consolidan y aplican juntos después del despacho. Por tanto, un evento que necesite observar una modificación debe recibir esa información en un contexto inmutable construido por el cliente antes de iniciar la operación, o el caso requiere una futura API de fases/continuaciones explícita; no se debe fingir que el coordinador actualiza automáticamente el contexto.

Los eventos derivados se procesan antes de lifecycle/reducción porque el dispatcher drena su cola FIFO antes de devolver. No se intercalan dispatch y aplicación de efectos.

## Fallos y garantías

- La primera fase fallida detiene la operación; las siguientes no se ejecutan.
- El resultado coordinado no publica estado base, proyección ni snapshot de efectos nuevos si cualquier fase falla.
- Se conserva un reporte de diagnóstico acotado que identifica fase, código de error y contadores; no conserva payloads arbitrarios ni mensajes/excepciones sin límite.
- El estado de entrada se devuelve/referencia sin modificación por el coordinador.
- Esto es **atomicidad de publicación del resultado**, no rollback. Si un handler, filtro o reducer incumple el contrato y muta objetos compartidos, servicios externos, archivos, red o bases de datos, el coordinador no puede deshacerlo.
- Las escrituras externas quedan fuera de la operación. Un cliente que requiera persistencia debe publicar después del éxito mediante su propio límite transaccional y definir idempotencia/reintentos por separado.
- El reloj es suministrado por el cliente; el coordinador no avanza tiempo automáticamente.

## Presupuestos agregados iniciales

`SimulationCoordinatorLimits` es el objeto inmutable de configuración para estos presupuestos. Sus valores predeterminados y techos duros son:

| Recurso | Predeterminado | Techo duro |
|---|---:|---:|
| Invocaciones de acciones | 10.000 | 10.000 |
| Postacciones programadas | 10.000 | 10.000 |
| Eventos procesados (incluidos derivados) | 10.000 | 100.000 |
| Evaluaciones de filtros/handlers | 100.000 | 1.000.000 |
| Intenciones de efecto | 10.000 | 100.000 |
| Transiciones de lifecycle | 20.000 | 200.000 |
| Invocaciones de reducers | 20.000 | 200.000 |

Los valores se pueden configurar por operación, nunca por encima del techo duro. La configuración rechaza cero, negativos y valores fuera del rango. El presupuesto de reducers puede superar en una unidad el de transiciones de lifecycle: cada transición instantánea produce una invocación de `ApplyInstantaneous`, y el pipeline realiza además exactamente una invocación final de `EvaluatePersistent`, incluso si no hubo transiciones. Por ello, la cota necesaria es `MaximumReducerInvocations <= MaximumLifecycleTransitions + 1`; se calcula con aritmética ampliada para evitar overflow. La clase de límites no aplica todavía esos presupuestos: la futura implementación debe incrementar contadores antes de encolar, acumular o invocar y fallar con un código estable al excederlos.

Los límites locales de cada pipeline siguen vigentes. Los presupuestos agregados no sustituyen límites de materialización por handler ni son una promesa de memoria exacta.

## Diagnóstico acotado

El reporte público de la primera versión contendrá:
- fase finalizada o fallida;
- código estable y categoría del error;
- contadores por recurso;
- índices de fase/evento/handler cuando estén disponibles;
- indicador de diagnóstico truncado.

No incluirá payloads, contextos, objetos de dominio, stack traces ni colecciones ilimitadas. Los detalles sensibles quedan en telemetría del cliente bajo su propia política. Cada campo textual del framework deberá tener longitud máxima documentada.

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
10. `now` se usa exactamente como se suministró; no hay avance implícito del reloj.
11. Se rechazan eventos externos en la primera API; el evento equivalente generado por acción sigue el orden causal documentado.
12. Diagnósticos respetan límites de tamaño y no retienen payloads ni excepciones arbitrarias.

## Decisiones cerradas para la primera versión

- **Eventos externos iniciales:** excluidos; la acción raíz es el único origen de la operación.
- **Diagnóstico:** reporte estructurado, acotado y sin payloads/stack traces.
- **Presupuestos:** usar la tabla anterior como defaults y techos duros iniciales.
- **Publicación/persistencia del cliente:** fuera del coordinador; el cliente decide cómo persistir el resultado después del éxito y define idempotencia.

La implementación queda autorizada para comenzar incrementalmente conforme a este contrato. El objeto de límites es la primera rebanada; no se declara implementado el coordinador ni integración entre pipelines.
