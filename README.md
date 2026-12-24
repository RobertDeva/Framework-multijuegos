# Framework Multijuegos

Framework modular para construir juegos con reglas, géneros, universos y escalas diferentes. El repositorio separa fundamentos genéricos, Runtime, módulos opcionales, adaptadores y proyectos cliente independientes.

## Estado actual

La solución .NET 8 contiene Core, Runtime y un primer módulo opcional de recursos. Core proporciona identidad, resultados/errores, tiempo lógico, reloj manual, aleatoriedad inyectable, ciclo de vida técnico, definiciones de acciones y condiciones.

Runtime ejecuta árboles acotados de acciones y postacciones, despacha eventos FIFO de forma determinista y planifica el lifecycle de efectos sobre snapshots. El contrato de reducción semántica aplica solicitudes instantáneas en orden causal y calcula una proyección persistente desde el estado base y los efectos activos. Los reducers pertenecen al juego/módulo y deben ser puros, deterministas y no mutar sus entradas. La composición global de acciones, eventos, lifecycle y reducers con un cliente real todavía está pendiente.

Resources es optativo y no impone políticas de gasto, regeneración o costes. No hay referencias a motores gráficos ni reglas de Mythical Exodus dentro de Core.

## Documentación

- [Arquitectura](docs/architecture/overview.md)
- [Inventario de migración](docs/migration/source-inventory.md)
- [Inventario detallado archivo por archivo](docs/migration/source-inventory-detailed.md)
- [Dependencias](docs/dependencies.md)
- [Ejecución de acciones](docs/runtime/action-execution.md)
- [Despacho de eventos](docs/runtime/event-dispatch.md)
- [Ciclo de vida de efectos](docs/runtime/effect-lifecycle.md)
- [Reducción semántica de efectos](docs/runtime/effect-reduction.md)
- [Hoja de ruta](docs/roadmap.md)
- [Decisiones arquitectónicas](docs/adr/)

## Validación

La CI ejecuta restore, build y test de FrameworkMultijuegos.sln con .NET 8. La rama de trabajo contiene la implementación de reducers y sus pruebas; consultar el [Pull Request #1](https://github.com/RobertDeva/Framework-multijuegos/pull/1) y sus workflows para el resultado validado más reciente.

El repositorio fuente [Game-Logic-motor](https://github.com/RobertDeva/Game-Logic-motor) se utiliza como referencia y permanece sin modificaciones.
