# ADR 0007: despacho explícito y determinista de eventos

- Estado: aceptado; alcance ampliado por ADRs 0008–0011.
- Fecha original: 2026-11-28.

## Contexto

El pipeline de acciones podía producir eventos e intenciones de efecto ordenados, pero no existía una etapa para entregar esos eventos a lógica reactiva. Un bus global o una infraestructura de suscripciones dinámicas añadiría ciclo de vida, concurrencia y estado ambiental antes de tener casos de uso que lo justificaran.

## Decisión

Introducir `EventDispatchPipeline<TContext,TEvent,TEffect>` dentro de Runtime con:

1. lote inicial explícito;
2. registro explícito e inmutable de handlers;
3. filtro `CanHandle` y handler `Handle` por contrato;
4. evaluación en orden de registro;
5. cola FIFO para eventos derivados;
6. límites configurables de eventos programados, evaluaciones e intenciones de efecto;
7. outputs publicados solo si toda la cascada termina con éxito.

Los handlers y filtros son planificadores puros: no mutan el contexto, evento, payloads ni estado externo. El pipeline conserva una traza de eventos procesados al fallar, pero descarta los outputs planificados.

## Consecuencias y estado actualizado

- La secuencia es reproducible si el contexto y los handlers cumplen el contrato determinista.
- El Runtime no necesita conocer tipos de eventos de un juego.
- Los juegos pueden definir filtros y handlers específicos sin introducir sus reglas en Core.
- No se promete rollback de mutaciones externas; el contrato puro es una obligación del handler, no una transacción impuesta por el framework.
- La frase histórica de que el lifecycle/aplicación de efectos estaba pendiente quedó supersedida por ADRs 0008–0010: hoy existen pipelines independientes de lifecycle y reducción semántica.
- La coordinación global de acciones, eventos, lifecycle y reducers sigue pendiente; la composición actual es manual.
- Los genéricos se pasan por referencia. Los snapshots de colecciones son superficiales y no garantizan deep immutability.
- ADR 0011 añade límites de salida de acciones y formaliza el contrato de inmutabilidad y publicación.

## Alternativas descartadas por ahora

- Bus global/ambiental: oculta dependencias y complica pruebas y orden.
- Suscripciones mutables durante el dispatch: requieren reglas de ciclo de vida y concurrencia no justificadas todavía.
- Ejecutar efectos directamente desde handlers: mezcla planificación y mutación, y hace imposible descartar outputs de forma segura ante un fallo posterior.
