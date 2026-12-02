# ADR 0006: ejecución acotada de acciones y postacciones

- Estado: aceptado como baseline histórico; ampliado por ADR 0007 y ADR 0011.
- Fecha original: 2026-11-27.

## Contexto histórico

Core ya definía acciones y precondiciones, pero no ejecutaba acciones. En la fecha de esta decisión todavía no existía un pipeline general de eventos, efectos ni postacciones. Se necesitaba una primera capacidad que permitiera ejecutar acciones compuestas sin acoplar el framework a reglas de un juego.

## Decisión original

Crear `FrameworkMultijuegos.Runtime` con un registro explícito de `ActionDefinition` + `IActionHandler` y un `ActionExecutionPipeline`.

Cada handler recibe un contexto explícito y devuelve postacciones, eventos e intenciones de efecto. El pipeline ejecuta postacciones en profundidad primero y en orden de declaración.

Protecciones originales:
- ciclo: un `ActionId` que reaparece en la ruta activa de ancestros se rechaza; repetir el mismo ID en ramas hermanas sí se permite;
- profundidad: raíz en profundidad cero; máximo configurable con techo duro de 64;
- invocaciones: máximo configurable con techo duro de 10.000;
- duplicados: no se permite registrar dos handlers para el mismo ID;
- fallos: precondiciones, errores de handler y excepciones se devuelven como fallos estables;
- atomicidad de salida: si cualquier nodo falla, el reporte no publica eventos ni efectos parciales.

Los handlers deben ser deterministas y no mutar contexto ni estado externo. Los cambios de estado se expresan como efectos para una fase de aplicación separada.

## Alcance añadido posteriormente

ADR 0007 añadió el despacho explícito de eventos. ADRs 0008–0010 añadieron lifecycle de efectos, transiciones causales y reducción semántica. ADR 0011 amplía los límites de salida de acciones, la validación antes de acumular y el contrato de inmutabilidad superficial/profunda.

## Estado actual y límites

- El pipeline de acciones sigue siendo una etapa independiente; no despacha eventos ni aplica efectos por sí mismo.
- Los límites cubren profundidad, invocaciones, snapshots por handler y totales de postacciones/eventos/efectos por árbol.
- Los outputs se publican solo si todo el árbol termina correctamente.
- La pureza de handlers es un contrato documentado, no una propiedad que el framework pueda imponer a cualquier objeto genérico.
- La atomicidad de publicación no implica rollback de mutaciones externas.
- No existe todavía un coordinador global ni ejecución asíncrona/paralela.

## Validación original

Las pruebas originales cubrían orden depth-first, múltiples postacciones, anidamiento, repetición entre hermanos, ciclos, límites de profundidad/invocaciones, precondiciones, fallos parciales, excepciones, registros duplicados y acciones desconocidas. Los nuevos límites y sus pruebas se registran en ADR 0011.
