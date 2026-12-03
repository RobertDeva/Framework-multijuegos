# ADR 0012: contrato propuesto de coordinación de simulación

- Estado: Propuesto; no implementado
- Fecha: 2026-12-03

## Contexto

Core y los pipelines de acciones, eventos, lifecycle y reducción existen como mecanismos independientes. El cliente todavía los compone manualmente. Añadir una fachada que solo invoque los pipelines no resolvería el orden causal, la visibilidad del estado, los fallos intermedios ni los límites agregados.

## Decisión propuesta

Diseñar un coordinador de una sola operación, explícitamente invocado por el cliente, con fases secuenciales:

1. validar entradas;
2. ejecutar el árbol de acciones;
3. despachar los eventos de acciones;
4. consolidar intenciones de efecto en orden estable;
5. aplicar lifecycle una vez en el instante lógico suministrado;
6. reducir efectos instantáneos y proyectar persistentes desde el estado base;
7. publicar un resultado completo únicamente tras el éxito de todas las fases.

Los contratos, datos genéricos y estados se consideran profundamente inmutables durante la operación. Handlers, filtros y reducers son puros/deterministas y describen cambios como outputs; el framework no puede impedir efectos secundarios arbitrarios.

## Semántica propuesta

Todos los handlers de eventos observan el contexto explícito de dispatch, no un estado mutado por reducers del mismo tick. Los eventos derivados se drenan FIFO antes de lifecycle/reducción. Los efectos de acciones preceden a los efectos de eventos al consolidarse. Los instantáneos se reducen en el orden del registro de transiciones de lifecycle. El coordinador no avanza el reloj ni ejecuta I/O.

Esta semántica es por fases, no un bucle iterativo. Si un caso exige que un evento observe un efecto aplicado antes de su dispatch, necesitará una API explícita de continuación/fases posterior; no se simulará esa dependencia implícitamente.

## Garantías y límites

La publicación coordinada solo ocurre tras el éxito de todas las fases. No hay rollback de mutaciones externas ni de objetos mutables compartidos. La persistencia externa queda fuera del coordinador. Los límites locales se mantienen y deberán complementarse con presupuestos agregados para impedir que el volumen se multiplique entre fases.

## Consecuencias

- No se introduce bus global, concurrencia, scheduler, persistencia, replay ni event sourcing.
- El resultado de fallo debe identificar fase y error sin presentar outputs parciales como confirmados.
- Las pruebas de aceptación se detallan en docs/runtime/simulation-coordination.md.
- La implementación queda bloqueada hasta resolver las decisiones abiertas de ese documento y probar los presupuestos agregados.
- Este ADR no declara que exista un coordinador en el código.