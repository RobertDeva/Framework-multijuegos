# ADR 0011: límites de outputs y contrato de planificación de acciones

- Estado: aceptado para la siguiente iteración de consolidación del Runtime.
- Fecha: 2026-12-02.

## Contexto

`ActionExecutionLimits` acotaba profundidad e invocaciones, pero `ActionHandlerResult.Success` materializaba las secuencias de postacciones, eventos y efectos sin un límite propio. Un handler podía entregar una secuencia enorme o infinita y provocar consumo descontrolado antes de que el pipeline pudiera validar el árbol. Además, los snapshots de solo lectura no hacían inmutables los objetos genéricos contenidos.

## Decisión

1. `ActionHandlerResult.Success` materializa cada colección con un techo duro de 10.000 elementos y detiene la enumeración al detectar el elemento 10.001.
2. Un exceso durante la materialización produce `ActionHandlerOutputLimitException`, con el tipo de output identificado. El pipeline lo convierte en `action.handler_output_limit_exceeded`.
3. `ActionExecutionLimits` permite configurar máximos por handler: postacciones, eventos y efectos.
4. También permite configurar máximos totales por árbol: postacciones programadas, eventos y efectos.
5. El pipeline valida todos los límites de un resultado antes de acumular cualquiera de sus outputs. Si se excede un límite, falla el árbol y el reporte no publica eventos ni efectos parciales.
6. Las postacciones programadas se cuentan antes de invocar sus hijos. Un exceso total falla antes de ejecutar la siguiente rama.
7. Se mantienen techos duros: 64 niveles, 10.000 invocaciones, 10.000 elementos por colección de handler, 10.000 postacciones programadas por árbol, 100.000 eventos por árbol y 100.000 efectos por árbol.
8. Los handlers y filtros deben ser deterministas y no mutar contexto, eventos, payloads, objetos alcanzables desde sus entradas ni estado externo. Los cambios se expresan como intenciones.
9. Contextos, eventos, efectos y payloads genéricos se pasan o conservan por referencia. Los wrappers read-only y snapshots protegen la estructura de colecciones, no los objetos anidados. Se prefieren tipos profundamente inmutables o copy-on-write.

## Garantías y límites

- La materialización de cada colección de salida queda acotada incluso antes de aplicar los límites configurables inferiores del pipeline.
- Los límites configurables por handler y árbol se validan antes de acumular outputs en el reporte.
- Los outputs del árbol solo se publican si todas las acciones terminan correctamente.
- Esto es atomicidad de publicación de outputs, no rollback transaccional.
- El framework no puede impedir que un handler mute objetos compartidos, realice I/O o asigne memoria antes de construir el resultado. La pureza y la inmutabilidad profunda son contratos que deben cumplir las implementaciones.
- Los enumeradores pueden lanzar excepciones; estas se convierten en un fallo estable del handler. No se garantiza que una secuencia defectuosa pueda deshacer efectos externos que haya producido su enumerador.

## Validación

Las pruebas verifican:
- enumeración acotada de una secuencia infinita;
- límites configurables por handler y por árbol para postacciones, eventos y efectos;
- rechazo de entradas nulas;
- ausencia de outputs parciales al fallar;
- rechazo de límites por encima de los techos duros;
- uso de contextos inmutables copy-on-write en postacciones;
- conservación de orden depth-first, ciclos, ramas hermanas, límites previos y excepciones.
