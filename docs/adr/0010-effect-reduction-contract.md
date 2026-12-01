# ADR 0010: contrato de reducción semántica de efectos

- Estado: aceptado para la primera integración del Runtime.
- Fecha: 2026-12-01.

## Contexto

El lifecycle registra instancias y transiciones, pero no aplica payloads al estado del juego. Aplicar cada efecto persistente mediante mutaciones incrementales exigiría operaciones inversas, sería vulnerable a expiraciones/reemplazos y podría acumular modificadores sobre una proyección anterior. No todos los efectos persistentes son estadísticas ni todos los payloads son reversibles.

## Decisión

Separar el estado autoritativo base de su proyección efectiva:

1. IEffectReducer.ApplyInstantaneous aplica una solicitud instantánea sobre el estado base y recibe el conjunto de efectos persistentes activos en el punto exacto de la transición.
2. IEffectReducer.EvaluatePersistent calcula la proyección efectiva completa desde el estado base actualizado y el snapshot final de efectos persistentes.
3. EffectReductionPipeline reconstruye el conjunto activo inicial revirtiendo el log de transiciones desde el snapshot final, reproduce el log hacia delante, valida que termina en el snapshot final y publica solo si todos los reducers tienen éxito.
4. Los reducers deben ser puros, deterministas y no mutar entradas ni estado externo. Los estados deben ser inmutables o tratados como inmutables.

## Garantías

El pipeline no publica estados intermedios. Ante fallos de lifecycle, fallos devueltos por reducers, resultados nulos o excepciones, el reporte devuelve la referencia exacta del estado base de entrada y ninguna proyección efectiva.

No se afirma rollback de mutaciones externas. La atomicidad depende del contrato de pureza; el Runtime no puede impedir que una implementación incorrecta mute objetos compartidos o realice I/O.

## Consecuencias

- Las solicitudes instantáneas respetan el orden causal y observan los efectos activos en ese instante.
- Los efectos persistentes se evalúan como una proyección completa, sin operaciones inversas universales.
- Los juegos conservan el control sobre las semánticas de sus payloads.
- Los ticks periódicos, schedulers, persistencia y coordinación transaccional global quedan fuera de esta decisión.
