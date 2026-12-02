# Inventario de migración: Game-Logic-motor

Este documento resume la migración. Para el detalle archivo por archivo —responsabilidad, dependencias/acoplamientos, pruebas, clasificación y destino— consulta el [inventario completo](source-inventory-detailed.md).

**Fuente:** RobertDeva/Game-Logic-motor, rama main  
**HEAD verificado:** c63d0f7dd182d6c7a15a54da552282f17e4e56e2  
**Árbol Git:** 67ac67b6c0ce84d255406eb63ba618a172b7a6bc  
**Destino:** RobertDeva/Framework-multijuegos  
**Rama de destino inspeccionada:** foundation/architecture-and-initial-extraction  
**HEAD de destino antes de esta actualización:** 2f2925f8c8fc81673adc583f06338d2b267ce363  
**Revisión:** 2026-12-02

La reinspección del 2 de diciembre confirmó que el HEAD de origen continúa en c63d0f7dd182d6c7a15a54da552282f17e4e56e2 y que el repositorio fuente solo tiene la rama main. No se modificó el repositorio fuente. El inventario previo clasifica 130 archivos versionados: 56 archivos C# de producción, 31 de pruebas, 32 Markdown, 5 proyectos .NET y 6 archivos de configuración/solución.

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
| Ejecución de acciones y postacciones | Runtime.Actions | Implementada con profundidad-first, detección de ciclos, límites de invocación y outputs acotados por handler/árbol |
| Despacho de eventos | Runtime.Events | Implementado con handlers explícitos, FIFO y límites de cascada |
| Ciclo de vida de efectos | Runtime.Effects | Modelo genérico de lifetime, stacking inicial, expiración, retirada por fuente y registro ordenado sobre snapshots |
| Reducción semántica de efectos | Runtime.Effects | Contrato puro para solicitudes instantáneas y proyección persistente; el juego conserva la semántica de payloads |
| Coordinación global | Runtime.Application | Pendiente; los pipelines se componen manualmente |
| Estadísticas | Modules.Statistics | Pendiente; candidato a evaluador efectivo reutilizable |
| Combate | Modules.Combat | Pendiente; separar parámetros configurables de reglas ME |

## Exclusiones de Mythical Exodus

Mantener fuera del Core: PlayerCharacter, PlayerClass, PlayerClassDefaults, CharacterAttribute, CharacterAttributes, MuertebenditaExecutionResolver, NemesisProgression, PlayerResurrectionState, ResurrectionState y las reglas concretas de energías, postura, ejecuciones, jefes y balance.

## Estado de la migración

- El repositorio fuente permanece intacto; su HEAD se verificó de nuevo el 2 de diciembre.
- El inventario detallado conserva la clasificación archivo por archivo de los 130 archivos fuente conocidos; todavía no se ha repetido un conteo recursivo completo de cada entrada durante esta ejecución.
- Core, Resources y Runtime mantienen proyectos separados. Runtime referencia Core; Resources no incorpora una dependencia artificial.
- Las acciones, eventos, lifecycle y reducción semántica existen como pipelines separados.
- Las colecciones de outputs y los payloads genéricos tienen protección estructural, no inmutabilidad profunda automática. Los contratos de pureza e inmutabilidad se documentan; no pueden imponerse a handlers arbitrarios.
- La integración end-to-end con un juego cliente y la coordinación global siguen pendientes.
- PR #1 continúa abierto como borrador y no se ha integrado en main.
