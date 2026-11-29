# Inventario de migración: Game-Logic-motor

Este documento resume la migración. Para el detalle archivo por archivo —responsabilidad, dependencias/acoplamientos, pruebas, clasificación y destino— consulta el [inventario completo](source-inventory-detailed.md).

**Fuente:** `RobertDeva/Game-Logic-motor`, rama `main`  
**HEAD verificado:** `c63d0f7dd182d6c7a15a54da552282f17e4e56e2`  
**Árbol Git:** `67ac67b6c0ce84d255406eb63ba618a172b7a6bc`  
**Destino:** `RobertDeva/Framework-multijuegos`  
**Revisión:** 2026-11-29

La reinspección confirmó cuatro commits de documentación desde `788b4a5517a3c55dbc9780826ae0692f65af1949`: se modificó el README y se añadió `docs/derived-statistics-growth-model.md`. No hubo cambios de código C# en el repositorio fuente. El inventario contiene 130 archivos versionados: 56 archivos C# de producción, 31 de pruebas, 32 Markdown, 5 proyectos .NET y 6 archivos de configuración/solución.

## Fundamentos extraídos al Core

| Origen | Destino | Estado |
|---|---|---|
| EntityId, Result<T>, GameError | Core/Primitives | Extraídos y probados |
| SimulationDuration, SimulationInstant | Core/Time | Extraídos y probados |
| IGameClock, ManualGameClock | Core/Time | Extraídos y probados |
| IRandomSource, SeededRandomSource | Core/Randomness | Adaptados y probados |
| DomainEntity, EntityLifecycleState | Core/Entities | Extraídos como EntityBase/EntityLifecycleState |
| ActionId, ActionDefinition | Core/Actions | Extraídos; describen y validan, no ejecutan |
| IGameCondition, ConditionEvaluation, ConditionFailure, ConditionSet | Core/Conditions | Extraídos y probados |

## Módulos y Runtime

| Capacidad | Destino | Estado |
|---|---|---|
| ResourceId, ResourcePool | Modules.Resources | Extraídos como estado acotado/inmutable; sin política de gasto/regeneración |
| Ejecución de acciones y postacciones | Runtime.Actions | Implementada con profundidad-first, detección de ciclos, límites y outputs ordenados |
| Despacho de eventos | Runtime.Events | Implementado con handlers explícitos, FIFO y límites de cascada |
| Ciclo de vida de efectos | Runtime.Effects | Modelo genérico de lifetime, stacking inicial, expiración y retirada por fuente; aplicación semántica pendiente |
| Estadísticas | Modules.Statistics | Pendiente; falta evaluador efectivo y lifecycle |
| Combate | Modules.Combat | Pendiente; separar parámetros configurables de reglas ME |

## Exclusiones de Mythical Exodus

Mantener fuera del Core: PlayerCharacter, PlayerClass, PlayerClassDefaults, CharacterAttribute, CharacterAttributes, MuertebenditaExecutionResolver, NemesisProgression, PlayerResurrectionState, ResurrectionState y las reglas concretas de energías, postura, ejecuciones, jefes y balance.

## Estado de la migración

- El repositorio fuente permanece intacto.
- El inventario detallado registra los 130 archivos versionados.
- La CI de fundamentos, Resources, acciones anidadas y despacho de eventos fue exitosa en los commits registrados en el PR #1.
- La implementación de lifecycle de efectos está pendiente de CI y debe validarse antes de considerarla aceptada.
- PR #1 continúa abierto como borrador; no se ha integrado en `main`.

El Runtime no debe describirse como aplicación completa de efectos hasta que exista un contrato de reducer/adapter que aplique payloads al estado de juego con garantías explícitas.
