# Hoja de ruta

## Fase 0 — Base verificable (completada)
- Reinspección de origen y destino.
- Inventario resumido y detallado del repositorio fuente.
- Solución .NET 8, Core inicial, pruebas y CI.
- Restore, build y test verificados en GitHub Actions.

## Fase 1 — Fundamentos (completada y validada)
- [x] EntityId, Result<T>, GameError.
- [x] SimulationDuration, SimulationInstant, IGameClock y ManualGameClock.
- [x] IRandomSource y generador determinista.
- [x] Ciclo de vida técnico Active/Removed mediante EntityBase.
- [x] ActionId, ActionDefinition y evaluación de condiciones.
- [x] Pruebas unitarias de invariantes y errores.

## Fase 2 — Runtime (pipelines independientes implementados; coordinación global pendiente)
- [x] Registro explícito de definiciones y handlers.
- [x] Ejecución de múltiples postacciones anidadas en profundidad primero y orden determinista.
- [x] Detección de ciclos por ActionId en la ruta de ancestros.
- [x] Límites configurables de profundidad e invocaciones con máximos duros.
- [x] Límites de materialización por handler y límites configurables por handler/árbol para postacciones, eventos y efectos.
- [x] Acumulación ordenada de eventos e intenciones de efecto; se publican solo si todo el árbol tiene éxito.
- [x] Contrato documentado de planificación pura/determinista para handlers y filtros; se reconoce que el framework no puede impedir mutaciones arbitrarias de objetos compartidos/estado externo.
- [x] Requisito de inmutabilidad profunda documentado para contextos, eventos, payloads y estados genéricos; los snapshots son estructurales y superficiales.
- [x] Despacho explícito de eventos con filtros/handlers registrados, orden determinista, cola FIFO y límites de cascada.
- [x] Modelo y lifecycle de efectos: lifetime instantáneo/permanente/temporizado, stacking inicial, expiración y retirada por fuente sobre snapshots.
- [x] Registro ordenado de transiciones de lifecycle para preservar expiración, sustitución, aplicación y retirada en su orden causal.
- [x] Contrato de reducers puros para solicitudes instantáneas y proyección persistente.
- [x] Reconstrucción/reproducción determinista del conjunto activo para que cada efecto instantáneo observe los efectos vigentes en su transición.
- [x] Publicación de estado base/proyección solo al completar los reducers; no se promete rollback de efectos externos.
- [ ] Coordinación end-to-end de acciones + eventos + lifecycle + reducción con fases, contextos observados, propagación causal y límites de fallo explícitos. Contrato de diseño propuesto en docs/runtime/simulation-coordination.md y ADR 0012; todavía no implementado.
- [ ] Pruebas de integración entre subsistemas cuando exista el coordinador; por ahora las composiciones son manuales.
- [x] Cerrar el contrato inicial: solo eventos originados por la acción raíz, diagnóstico estructurado/acotado y presupuestos agregados con defaults y techos duros documentados en simulation-coordination.md.
- [x] Primer incremento de coordinación: SimulationCoordinatorLimits como configuración inmutable con validación de rangos y coherencia entre presupuesto de reducers (transiciones instantáneas + una proyección persistente final) y transiciones. Los contadores y la aplicación de presupuestos siguen pendientes.
- [ ] Implementar SimulationCoordinator por etapas, con pruebas de frontera para cada presupuesto y fallos por fase.
- [ ] Ticks periódicos/scheduler de efectos, únicamente si un caso de uso lo exige.

## Fase 3 — Módulos compartidos
- [x] Primer módulo opcional Resources: ResourceId y ResourcePool como estado acotado/inmutable.
- [ ] Estadísticas genéricas: evaluador de estadísticas efectivo y contrato de stacking configurables.
- [ ] Combate configurable como módulo opcional.
- [ ] Pruebas con reglas distintas de Mythical Exodus.

## Fase 4 — Primer cliente
- Adaptador de Mythical Exodus y pruebas de paridad contra el motor de referencia.
- No reescribir el repositorio fuente durante la extracción.

## Fase 5 — Segundo cliente y herramientas
- Validar con un juego de Cielo de Cristal y, posteriormente, herramientas de creación geográfica/contenido cuando existan requisitos y datos validados.

## Criterios de aceptación por fase
1. El código compila con nullable y warnings como errores.
2. Las pruebas cubren invariantes, casos límite y errores esperados.
3. La CI ejecuta restore, build y test sobre la rama/PR.
4. Las dependencias y los límites Core/módulo/cliente están documentados.
5. El inventario y la matriz de extracción reflejan el estado real.
6. No se marca una fase completa hasta verificar todos los puntos aplicables.

Una fase puede estar implementada y seguir pendiente de validación; no se confunden ambos estados.
