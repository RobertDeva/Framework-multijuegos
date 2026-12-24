# ADR 0008: ciclo de vida de efectos sobre snapshots inmutables

- Estado: aceptado para la primera etapa de lifecycle del Runtime.
- Fecha: 2026-11-29.

## Contexto

Acciones y eventos producen intenciones de efecto, pero Runtime todavía no administra instancias persistentes, expiración ni retirada por fuente. Incorporar aplicación directa sobre objetos arbitrarios del juego prometería garantías transaccionales que el framework no puede imponer si los handlers mutan estado externo.

## Decisión

Introducir un pipeline genérico de lifecycle sobre snapshots:

1. IDs de objetivo, fuente y efecto, y payload opaco suministrados por cliente/módulo.
2. Lifetime explícito: instantáneo, permanente o temporizado.
3. Stacking inicial configurable por solicitud: permitir múltiples, ignorar nueva o reemplazar coincidencias.
4. Clave de stacking formada por (TargetId, EffectId), independiente de la fuente.
5. Expiración determinista en el reloj lógico cuando ExpiresAt <= now.
6. Retirada explícita por SourceId.
7. InstanceId secuencial determinista dentro de una línea de estado.
8. Límites de aplicaciones por lote y efectos activos.
9. Si una aplicación falla, el reporte devuelve el snapshot original y descarta todos los outputs planificados.

Los efectos instantáneos se exponen como solicitudes para el cliente; no se aplican directamente al estado de juego. Los payloads se conservan por referencia y deben ser inmutables o tratarse como tales.

## Consecuencias

- Runtime administra ciclo de vida sin conocer estadísticas, buffs, debuffs, muerte, equipamiento ni reglas de un juego.
- Las políticas de stacking son explícitas y no incluyen todavía acumulación de intensidad, refresh, prioridades o inmunidades.
- El pipeline no promete rollback de mutaciones externas. La garantía cubre únicamente la publicación de un nuevo snapshot y sus outputs.
- La aplicación semántica de payloads y la evaluación de efectos persistentes quedan pendientes de un contrato de reducer/adapter.
- Se pueden probar expiración y retirada sin introducir un reloj global o scheduler.

## Alternativas descartadas por ahora

- Mutar entidades de juego desde Runtime: acopla el framework al modelo del cliente y no permite rollback genérico.
- Añadir stacking de intensidad universal: el significado y las operaciones dependen del módulo/juego.
- Añadir bus o scheduler global: no hay todavía un caso que justifique estado ambiental y concurrencia.
