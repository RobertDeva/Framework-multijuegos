# Dependencias y límites entre proyectos

## Plataforma

- Target framework: .NET 8 (`net8.0`).
- Lenguaje: C# 12.
- Nullable reference types: habilitado.
- Warnings como errores: habilitado.
- Build determinista: habilitado.
- La lógica de producción no depende de Unity, Unreal, Godot ni de otro motor gráfico.

## Grafo de proyectos

```text
FrameworkMultijuegos.Core
    ↑
FrameworkMultijuegos.Runtime
    ↑
FrameworkMultijuegos.Runtime.Tests

FrameworkMultijuegos.Modules.Resources
    ↑
FrameworkMultijuegos.Modules.Resources.Tests

FrameworkMultijuegos.Core
    ↑
FrameworkMultijuegos.Core.Tests
```

La flecha indica referencia de proyecto. Resources no referencia Core porque su modelo actual solo usa identificadores propios y valores decimales; no se añade una dependencia artificial. Runtime referencia Core para acciones, condiciones, instantes y duraciones de simulación. El lifecycle de efectos permanece en Runtime y utiliza esos tipos sin introducir dependencias hacia módulos o juegos clientes.

## Dependencias externas directas

Las dependencias externas están limitadas a proyectos de pruebas:

| Paquete | Versión | Uso |
|---|---:|---|
| `Microsoft.NET.Test.Sdk` | 17.12.0 | Integración con VSTest |
| `xunit` | 2.9.2 | Framework de pruebas |
| `xunit.runner.visualstudio` | 2.8.2 | Adaptador de xUnit para VSTest; assets privados |

Los tres proyectos de pruebas usan el mismo conjunto de versiones. Los proyectos de producción solo usan bibliotecas de .NET.

## CI verificada

El workflow ejecuta:

1. `dotnet restore FrameworkMultijuegos.sln`
2. `dotnet build FrameworkMultijuegos.sln --configuration Release --no-restore`
3. `dotnet test FrameworkMultijuegos.sln --configuration Release --no-build --verbosity normal`

En el commit `62029dc5c6bae7ff595d739bb4bc1623c1503c76`, Restore, Build y Test finalizaron correctamente tanto en push como en pull request. Build registró cero warnings y cero errores. Se ejecutaron 69 pruebas: 23 Core, 9 Resources y 37 Runtime, todas aprobadas.

- [CI push](https://github.com/RobertDeva/Framework-multijuegos/actions/runs/46410359360)
- [CI pull request](https://github.com/RobertDeva/Framework-multijuegos/actions/runs/46410367506)

## Actualizaciones automatizadas

La rama de trabajo incorpora `.github/dependabot.yml` con comprobaciones semanales para NuGet en los seis directorios de proyectos y para GitHub Actions en `/.github/workflows`. La configuración usa la opción `directories` para cubrir manifiestos distribuidos por la solución.

Dependabot solo leerá esta configuración desde la rama por defecto; por tanto, los avisos/version updates configurados no deben considerarse activos hasta que el cambio sea revisado e integrado en `main`. La PR permanece en borrador y no se ha integrado.

## Auditoría pendiente

No se ha ejecutado todavía un informe específico de vulnerabilidades NuGet ni se ha verificado el estado de Dependabot alerts/security updates en la configuración del repositorio. La configuración de actualizaciones de versión no equivale a una auditoría de vulnerabilidades ni demuestra que no existan paquetes vulnerables.

Antes de publicar paquetes o ampliar dependencias de producción, ejecutar una auditoría de dependencias directas y transitivas y confirmar que los avisos de seguridad del repositorio están habilitados.
