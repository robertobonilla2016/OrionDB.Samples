# OrionDB.Samples

Ejemplos de uso de **OrionDB**, la base de datos embebida para .NET de [Orion Software Consulting](https://www.orionsoftwareconsulting.com): un solo archivo `.oriondb`, decimales exactos, cifrado gratis y sin binarios nativos.

El código de los ejemplos es libre (licencia MIT). El motor OrionDB es gratuito (freeware) y se distribuye con su propia EULA dentro del paquete `OrionDB.Data`.

| Ejemplo | Plataforma | Qué muestra |
|---|---|---|
| [MauiTestOrionDB](MauiTestOrionDB/) | .NET MAUI · Android | Login y 4 CRUD (Categorías, Productos, Clientes, Proveedores) con llaves foráneas, `UNIQUE`, `CHECK`, `DECIMAL` y búsqueda sin acentos |

## Descargas

En [Releases](../../releases) está cada ejemplo en `.zip` y, cuando aplica, el APK de Android listo para instalar.

## Requisitos

- .NET SDK 10.0.400 o superior en la banda 10.0.4xx, con la carga de trabajo `maui-android` (`dotnet workload install maui-android`).
- Visual Studio 2026 o la CLI de `dotnet`.

## Nota sobre el paquete OrionDB.Data

Mientras `OrionDB.Data` se publica en nuget.org, cada ejemplo trae el paquete en su carpeta `nuget-local`, declarada en su `nuget.config`. No hace falta configurar nada: se restaura solo al compilar.
