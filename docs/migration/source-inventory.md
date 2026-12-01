# Inventario de migración: Game-Logic-motor

Este documento resume la migración. Para el detalle archivo por archivo —responsabilidad, dependencias/acoplamientos, pruebas, clasificación y destino— consulta el inventario completo en source-inventory-detailed.md.

**Fuente:** RobertDeva/Game-Logic-motor, rama main  
**HEAD verificado:** c63d0f7dd182d6c7a15a54da552282f17e4e56e2  
**Árbol Git:** 67ac67b6c0ce84d255406eb63ba618a172b7a6bc  
**Destino:** RobertDeva/Framework-multijuegos  
**Revisión:** 2026-12-01

La reinspección del 1 de diciembre confirmó que el HEAD de origen continúa en c63d0f7dd182d6c7a15a54da552282f17e4e56e2. El árbol recursivo contiene 161 entradas, incluyendo directorios; el inventario clasifica 130 archivos versionados: 56 archivos C# de producción, 31 de pruebas, 32 Markdown, 5 proyectos .NET y 6 archivos de configuración/solución. No se modificó el repositorio fuente.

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
| Ciclo de vida de efectos | Runtime.Effects | Modelo genérico de lifetime, stacking inicial, expiración, retirada por fuente y registro ordenado sobre snapshots |
| Reducción semántica de efectos | Runtime.Effects | Contrato puro para solicitudes instantáneas y proyección persistente; el juego conserva la semántica de payloads |
| Estadísticas | Modules.Statistics | Pendiente; candidato a evaluador efectivo reutilizable |
| Combate | Modules.Combat | Pendiente; separar parámetros configurables de reglas ME |

## Exclusiones de Mythical Exodus

Mantener fuera del Core: PlayerCharacter, PlayerClass, PlayerClassDefaults, CharacterAttribute, CharacterAttributes, MuertebenditaExecutionResolver, NemesisProgression, PlayerResurrectionState, ResurrectionState y las reglas concretas de energías, postura, ejecuciones, jefes y balance.

## Estado de la migración

- El repositorio fuente permanece intacto; su HEAD y árbol se verificaron de nuevo el 1 de diciembre.
- El inventario detallado conserva la clasificación archivo por archivo de los 130 archivos fuente.
- Core, Resources y Runtime mantienen proyectos separados. Runtime solo referencia Core; Resources no incorpora una dependencia artificial.
- La CI de la rama de trabajo pasó para los cambios previos de lifecycle y configuración de dependencias.
- El reducer genérico se implementa en Runtime y requiere validación de CI antes de considerarse aceptado.
- La integración end-to-end con acciones, eventos y un juego cliente sigue pendiente.
- PR #1 continúa abierto como borrador; no se ha integrado en main.
