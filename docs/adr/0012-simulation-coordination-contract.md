# ADR 0012: contrato de coordinación de simulación

- Estado: Aceptado como contrato de diseño; implementación end-to-end pendiente
- Fecha: 2026-12-03
- Actualizado: 2026-12-22

## Contexto

Core y los pipelines de acciones, eventos, lifecycle y reducción existen como mecanismos independientes. El cliente todavía los compone manualmente. Añadir una fachada que solo invoque los pipelines no resolvería el orden causal, la visibilidad del estado, los fallos intermedios ni los límites agregados.

## Decisión

La primera versión del coordinador será una operación explícita, secuencial y de una sola raíz de acción. No aceptará eventos externos iniciales: si un cliente necesita iniciar por un hecho externo, lo expresará mediante una acción raíz. Esto mantiene un origen causal único y un único punto de entrada acotado.

Las fases serán:

1. validar entradas;
2. ejecutar el árbol de acciones;
3. despachar los eventos producidos por las acciones;
4. consolidar intenciones de efecto en orden estable;
5. aplicar lifecycle una vez en el instante lógico suministrado;
6. reducir efectos instantáneos y proyectar persistentes desde el estado base;
7. publicar un resultado completo únicamente tras el éxito de todas las fases.

Los diagnósticos serán estructurados y acotados: fase, código estable, contadores e índices disponibles. No conservarán payloads, contextos, stack traces ni colecciones ilimitadas.

Los presupuestos agregados iniciales y sus techos son los establecidos en `docs/runtime/simulation-coordination.md`. Se validarán antes de encolar, acumular o invocar; ningún valor configurable podrá superar el techo duro.

## Semántica

Todos los handlers de eventos observan el contexto explícito de dispatch, no un estado mutado por reducers del mismo tick. Los eventos derivados se drenan FIFO antes de lifecycle/reducción. Los efectos de acciones preceden a los efectos de eventos al consolidarse. Los instantáneos se reducen en el orden del registro de transiciones de lifecycle. El coordinador no avanza el reloj ni ejecuta I/O.

Esta semántica es por fases, no un bucle iterativo. Si un caso exige que un evento observe un efecto aplicado antes de su dispatch, necesitará una API explícita de continuación/fases posterior.

## Garantías y límites

La publicación coordinada solo ocurre tras el éxito de todas las fases. No hay rollback de mutaciones externas ni de objetos mutables compartidos. La persistencia externa queda fuera del coordinador. Los handlers, filtros y reducers deben ser puros, deterministas y producir intenciones/nuevos estados; el framework no puede imponer esta regla para objetos genéricos.

## Consecuencias

- No se introduce bus global, concurrencia, scheduler, persistencia, replay ni event sourcing.
- Los eventos externos quedan fuera de la primera versión.
- Los fallos se diagnostican sin exponer outputs parciales como confirmados.
- Las pruebas de aceptación se detallan en docs/runtime/simulation-coordination.md.
- El coordinador puede implementarse incrementalmente conforme a este contrato; este ADR no declara que exista en el código.

## Seguimiento de implementación — 2026-12-22

Se añadió `SimulationCoordinatorLimits` como primera unidad de código del contrato. El presupuesto predeterminado de reducers es 20.001 para cubrir 20.000 transiciones instantáneas y una evaluación persistente final. La validación admite como máximo una invocación adicional respecto del presupuesto de transiciones de lifecycle: una por transición instantánea y una evaluación persistente final obligatoria. La validación usa aritmética ampliada. El objeto no ejecuta ni cuenta trabajo y no implica que exista un coordinador. La integración de contadores y la orquestación de fases quedan pendientes de implementación y pruebas.
