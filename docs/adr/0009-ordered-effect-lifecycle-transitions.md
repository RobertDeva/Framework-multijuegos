# ADR 0009: registro ordenado de transiciones del ciclo de vida de efectos

- Estado: aceptado.
- Fecha: 2026-11-30.

## Contexto

Los reportes del lifecycle exponían colecciones separadas de efectos aplicados, instantáneos, ignorados y retirados. Esas vistas permiten inspección, pero pierden el orden causal entre categorías. En un mismo lote, una solicitud puede crear una instancia y una solicitud posterior con `ReplaceExisting` retirarla antes de finalizar el lote. Un reducer que concatenase las colecciones no podría reconstruir correctamente esa secuencia.

## Decisión

Cada `EffectLifecycleReport` expone `Transitions`, un registro inmutable, secuenciado desde cero y ordenado según la operación:

1. `Apply` registra primero las expiraciones del estado previo.
2. Procesa las solicitudes en su orden original.
3. Una sustitución registra las retiradas coincidentes antes de registrar la nueva instancia.
4. Los efectos instantáneos e ignorados se registran en su posición de solicitud.
5. `Advance` y `RemoveBySource` registran retiradas según el orden del snapshot de entrada.

Cada transición contiene exactamente el dato pertinente: instancia para aplicación/retirada, solicitud para instantáneo/ignorado y motivo para retirada. Las colecciones filtradas existentes se conservan por compatibilidad y conveniencia.

Los reducers semánticos deben consumir el registro ordenado. Los lotes fallidos conservan la garantía previa: estado de entrada exacto y ninguna transición planificada publicada.

## Consecuencias

- Se preserva la causalidad necesaria para aplicar y retirar contribuciones persistentes sin inferir orden a partir de colecciones separadas.
- El contrato no define cómo se combinan valores, estadísticas ni efectos del juego.
- La aplicación semántica y su atomicidad siguen requiriendo reducers puros sobre estado inmutable o un almacenamiento transaccional explícito.
