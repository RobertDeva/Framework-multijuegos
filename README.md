# Framework Multijuegos

Framework modular para desarrollar juegos de distintos géneros y universos a partir de un núcleo lógico reutilizable.

El desarrollo comienza con una extracción controlada de componentes genéricos desde [Game-Logic-motor](https://github.com/RobertDeva/Game-Logic-motor). Ese repositorio permanece como proyecto de referencia y no será modificado por esta migración.

## Estado

La solución .NET 8 tiene Core, Runtime y un primer módulo opcional de recursos. Se han extraído identidad, resultados/errores, tiempo lógico, reloj manual, aleatoriedad determinista, ciclo de vida técnico, definiciones de acciones y condiciones. Runtime ejecuta árboles acotados de acciones, despacha eventos FIFO deterministas y administra snapshots del ciclo de vida de efectos (lifetime, stacking inicial, expiración y retirada por fuente). Los payloads instantáneos y persistentes todavía requieren aplicación semántica mediante adaptadores/reducers del juego.

El PR #1 permanece abierto en borrador y no se ha integrado en `main`. El commit `70d534680db4014223a403192c42b178d11b9f59` pasó restore, build y test en CI de push y PR: 66 pruebas aprobadas (Core 23, Resources 9, Runtime 34), 0 warnings y 0 errores de .NET.

## Documentación

- [Arquitectura objetivo](docs/architecture/overview.md)
- [Inventario resumido](docs/migration/source-inventory.md)
- [Inventario detallado archivo por archivo](docs/migration/source-inventory-detailed.md)
- [Dependencias y referencias entre proyectos](docs/dependencies.md)
- [Ejecución de acciones en Runtime](docs/runtime/action-execution.md)
- [Despacho de eventos en Runtime](docs/runtime/event-dispatch.md)
- [Ciclo de vida de efectos](docs/runtime/effect-lifecycle.md)
- [Hoja de ruta y criterios de avance](docs/roadmap.md)
- [Decisiones arquitectónicas](docs/adr/)
