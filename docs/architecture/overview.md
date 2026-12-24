# Arquitectura objetivo

## Propósito

Framework Multijuegos proporciona mecanismos reutilizables para construir juegos con reglas, universos, géneros y escalas diferentes. No define el contenido ni las reglas de ningún juego concreto.

## Capas

1. **Core**: tipos fundamentales e invariantes pequeñas y deterministas. No depende de motores gráficos, almacenamiento ni aplicaciones.
2. **Runtime**: orquesta acciones/postacciones, despacho explícito de eventos y lifecycle de efectos sobre snapshots. Incluye un contrato genérico de reducción semántica: aplica solicitudes instantáneas en orden causal y calcula proyecciones persistentes. Los reducers los implementan los juegos o módulos; Runtime no conoce el significado de los payloads ni reglas de dominio.
3. **Módulos compartidos**: capacidades opcionales y componibles (combate, estadísticas, recursos, inventario, IA, economía, misiones, progresión y narrativa). Ningún juego debe cargar módulos que no necesite.
4. **Adaptadores/hosts**: integración con persistencia, presentación, motores de juego, schedulers específicos y procesos Headless. Los adaptadores conectan los contratos del framework con servicios externos; no trasladan sus políticas al Core.
5. **Proyectos de juego**: contienen reglas, contenido, balance, narrativa, identidad, reducers concretos y composición de módulos específicos.

## Reglas de dependencia

- Core no conoce juegos clientes ni motores.
- Runtime depende de Core y expone mecanismos de orquestación; los reducers de dominio se suministran desde el exterior.
- Los módulos dependen de Core y declaran sus contratos.
- Los juegos deciden qué módulos componen su experiencia.
- Infrastructure implementa puertos definidos por capas internas; no impone políticas de dominio.
- Las dependencias se dirigen hacia abstracciones estables.

## Composición

La primera versión usa composición explícita por código y configuración validada. No se añade carga dinámica de plugins, reflexión generalizada ni un contenedor DI propio hasta que exista un caso real que lo requiera.

## Límites

No se presupone ECS, event sourcing, multijugador distribuido, scripting, editor visual ni simulación geográfica universal. Son decisiones futuras sujetas a requisitos y prototipos. El Runtime no ofrece rollback de efectos externos: la publicación atómica de resultados depende de reducers puros y estados inmutables o tratados como inmutables.
