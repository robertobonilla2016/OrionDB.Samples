# Maui Test OrionDB

App .NET MAUI (objetivo principal **Android**) de prueba para **OrionDB**: login fijo y un menú con 4 CRUD completos.

- **Login:** usuario `admin`, contraseña `admin`.
- **Menú:** Inicio (totales por tabla) + Categorías, Productos, Clientes y Proveedores. Cada uno lista, busca, crea, edita y elimina (tocar una fila para editar; deslizar a la izquierda o el botón *Eliminar* para borrar).
- **Base de datos:** archivo `tienda.oriondb` en `FileSystem.AppDataDirectory` (en Android: `/data/data/com.orionsoftwareconsulting.mauitestoriondb/files/`). Se crea sola con datos de ejemplo la primera vez.

📘 **[Guía del código paso a paso](GUIA.md)**: cómo se usa cada método de OrionDB en este ejemplo (conexión, parámetros, consultas, INSERT/UPDATE/DELETE, transacciones, errores, pantallas). · **[Code guide in English](GUIDE.en.md)**

**Probarlo sin compilar:** descarga `MauiTestOrionDB.apk` de [Releases](../../../releases) e instálalo en un teléfono Android 5.0 o superior (hay que permitir "instalar apps de origen desconocido").

<p>
  <img src="capturas/menu.png" width="260" alt="Menú principal">
  <img src="capturas/productos.png" width="260" alt="Lista de productos">
  <img src="capturas/error-llave-foranea.png" width="260" alt="OrionDB protege las llaves foráneas">
</p>

## Estructura

```
global.json            SDK 10.0.400 (tiene la carga de trabajo maui-android)
nuget.config           fuentes NuGet (ver abajo)
nuget-local/           OrionDB.Data.1.0.0.nupkg (temporal, hasta publicarlo en nuget.org)
MauiTestOrionDB.slnx
src/MauiTestOrionDB/
  Data/Schema.cs        CREATE TABLE + datos de ejemplo
  Data/Database.cs      conexiones OrionDbConnection, consultas async con parámetros
  Data/Repositorios.cs  CRUD de las 4 tablas (INSERT ... RETURNING id, JOIN, LIKE con COLLATE ES_CI_AI)
  Models/Entidades.cs   Categoria, Producto, Cliente, Proveedor
  Services/             AuthService (admin/admin), Ui (mensajes y validaciones)
  Pages/                Login, Menú, y para cada entidad una lista + un formulario
```

## Lo que se aprovecha de OrionDB

- `DECIMAL(18,2)` exacto para precios y límites de crédito.
- Llaves foráneas activas: no se puede borrar una categoría con productos (`ON DELETE RESTRICT`); al borrar un proveedor, sus productos quedan sin proveedor (`ON DELETE SET NULL`).
- `UNIQUE` y `CHECK` (precio, existencia y crédito ≥ 0). Los errores llegan como `ConstraintViolationException` y se muestran tal cual al usuario, en español.
- Collation `ES_CI_AI`: "jose" encuentra "José"; "BEBIDAS" choca con "Bebidas".

## Paquete OrionDB.Data: hoy local, mañana nuget.org

`OrionDB.Data` todavía **no está publicado en nuget.org**, así que el proyecto lo toma de la carpeta `nuget-local`, declarada en `nuget.config`:

```xml
<add key="oriondb-local" value="nuget-local" />
```

El `.csproj` ya lo referencia como un paquete normal (`<PackageReference Include="OrionDB.Data" Version="1.0.0" />`). Cuando se publique en nuget.org:

1. Borrar en `nuget.config` la línea `oriondb-local` y su bloque `<packageSource key="oriondb-local">` del `packageSourceMapping`.
2. Borrar la carpeta `nuget-local`.
3. Si la versión publicada es la misma 1.0.0, limpiar la copia en caché para que no use la local: `dotnet nuget locals global-packages --clear` (o borrar solo `%USERPROFILE%\.nuget\packages\oriondb.data`).

Para actualizar el paquete local con cambios del motor: en el repositorio OrionDB ejecutar `build\pack.ps1`, copiar `artifacts\nuget\OrionDB.Data.1.0.0.nupkg` a `nuget-local` y borrar `%USERPROFILE%\.nuget\packages\oriondb.data\1.0.0`.

## Compilar y ejecutar

Visual Studio: abrir `MauiTestOrionDB.slnx`, elegir el emulador o el teléfono Android y F5.

Consola:

```powershell
dotnet build src\MauiTestOrionDB -f net10.0-android -t:Install
```

APK de Release (firmado con la llave de depuración):

```powershell
dotnet publish src\MauiTestOrionDB -f net10.0-android -c Release
```
