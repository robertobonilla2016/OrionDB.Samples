**Español** · [English](GUIDE.en.md)

# Guía del código: cómo usa OrionDB el ejemplo MauiTestOrionDB

Esta guía recorre el código C# del ejemplo, archivo por archivo y método por método. Explica qué hace cada pieza, por qué está escrita así y cómo copiarla en tu propia app. Todos los fragmentos son el código real del repositorio.

## Índice

1. [Cómo está organizado](#1-cómo-está-organizado)
2. [Agregar OrionDB al proyecto](#2-agregar-oriondb-al-proyecto)
3. [Registro de servicios: `MauiProgram.cs`](#3-registro-de-servicios-mauiprogramcs)
4. [La clase `Database`: conexión y comandos](#4-la-clase-database-conexión-y-comandos)
5. [El esquema: `Schema.cs`](#5-el-esquema-schemacs)
6. [Los repositorios: el CRUD](#6-los-repositorios-el-crud)
7. [Manejo de errores de OrionDB](#7-manejo-de-errores-de-oriondb)
8. [Las pantallas](#8-las-pantallas)
9. [Receta: agregar un quinto CRUD](#9-receta-agregar-un-quinto-crud)
10. [Más allá del ejemplo](#10-más-allá-del-ejemplo)

---

## 1. Cómo está organizado

```
src/MauiTestOrionDB/
├── MauiProgram.cs           arranque: registra la base y los repositorios
├── App.xaml.cs              cambia entre el login y el menú
├── AppShell.xaml            menú lateral con los 4 catálogos
├── Data/
│   ├── Database.cs          ÚNICA clase que habla con OrionDB (OrionDbConnection, OrionDbCommand...)
│   ├── Schema.cs            CREATE TABLE + datos de ejemplo
│   └── Repositorios.cs      un repositorio por tabla: Listar, Guardar, Eliminar
├── Models/Entidades.cs      Categoria, Producto, Cliente, Proveedor (clases simples)
├── Services/
│   ├── AuthService.cs       login fijo admin/admin + ServiceLocator
│   └── Ui.cs                mensajes, confirmaciones y lectura de números
└── Pages/                   Login, Menú, y por cada tabla una lista y un formulario
```

El camino de una operación siempre es el mismo:

```
Página (XAML + code-behind)  →  Repositorio (SQL de una tabla)  →  Database (ADO.NET)  →  OrionDB  →  tienda.oriondb
```

- Las **páginas** no escriben SQL: solo llaman a `ListarAsync`, `GuardarAsync` y `EliminarAsync`.
- Los **repositorios** tienen el SQL y convierten filas en objetos.
- **`Database`** es la única clase que usa el proveedor ADO.NET de OrionDB (namespace `OrionDB.Data`). Si mañana cambias de motor, solo cambia esa clase.

OrionDB es un proveedor **ADO.NET** estándar: sus clases heredan de `System.Data.Common` (`DbConnection`, `DbCommand`, `DbDataReader`...). Si ya usaste SQL Server o SQLite desde C#, todo te va a resultar conocido.

---

## 2. Agregar OrionDB al proyecto

En el `.csproj`:

```xml
<PackageReference Include="OrionDB.Data" Version="1.0.0" />
```

El paquete trae una sola DLL, `OrionDB.dll`, sin binarios nativos. Por eso funciona igual en Android, Windows, Linux y macOS, y es compatible con *trimming* y Native AOT.

Mientras el paquete no esté en nuget.org, este ejemplo lo toma de la carpeta `nuget-local`. Eso se declara en `nuget.config`:

```xml
<packageSources>
  <add key="oriondb-local" value="nuget-local" />
  <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
</packageSources>
<packageSourceMapping>
  <packageSource key="oriondb-local"><package pattern="OrionDB.*" /></packageSource>
  <packageSource key="nuget.org"><package pattern="*" /></packageSource>
</packageSourceMapping>
```

`packageSourceMapping` obliga a que todo lo que empiece con `OrionDB.` salga de la carpeta local y el resto de nuget.org. Cuando el paquete se publique, se borra la fuente `oriondb-local` y la carpeta, y el código no cambia.

---

## 3. Registro de servicios: `MauiProgram.cs`

```csharp
var espanol = new System.Globalization.CultureInfo("es-SV");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = espanol;
System.Globalization.CultureInfo.CurrentUICulture = espanol;
```

OrionDB trae sus mensajes en español e inglés y elige según `CultureInfo.CurrentUICulture`. Como la app está en español, se fija la cultura de interfaz en español. Así el mensaje "No se puede borrar ni cambiar la llave..." sale en español aunque el teléfono esté en inglés. `DefaultThreadCurrentUICulture` hace que también aplique a los hilos donde terminan las operaciones `async`.

```csharp
builder.Services.AddSingleton(_ => new Database(Path.Combine(FileSystem.AppDataDirectory, "tienda.oriondb")));
builder.Services.AddSingleton<CategoriasRepositorio>();
builder.Services.AddSingleton<ProveedoresRepositorio>();
builder.Services.AddSingleton<ClientesRepositorio>();
builder.Services.AddSingleton<ProductosRepositorio>();
builder.Services.AddSingleton<ResumenRepositorio>();
builder.Services.AddSingleton<AuthService>();
```

- **`FileSystem.AppDataDirectory`** es la carpeta privada de la app. En Android es `/data/data/<paquete>/files`. OrionDB nunca inventa rutas: recibe la ruta completa del archivo que tú le das.
- Todo se registra como **singleton**: hay una sola `Database` y un solo repositorio de cada tipo en toda la app. Es seguro porque ninguna de esas clases guarda una conexión abierta (ver la sección 4).

```csharp
var app = builder.Build();
ServiceLocator.Provider = app.Services;
```

`ServiceLocator` (en `Services/AuthService.cs`) guarda el contenedor para que las páginas pidan sus servicios con `ServiceLocator.Get<T>()`:

```csharp
public static class ServiceLocator
{
    public static IServiceProvider Provider { get; set; } = default!;
    public static T Get<T>() where T : notnull => Provider.GetRequiredService<T>();
}
```

---

## 4. La clase `Database`: conexión y comandos

`Data/Database.cs` es el corazón del ejemplo. Es la única clase que usa directamente `OrionDB.Data`.

### 4.1 Constructor y cadena de conexión

```csharp
public Database(string path)
{
    Path = path;
    _connectionString = new OrionDbConnectionStringBuilder
    {
        DataSource = path,
        Mode = OrionDbOpenMode.ReadWriteCreate,
    }.ConnectionString;
}
```

- **`OrionDbConnectionStringBuilder`** arma la cadena de conexión sin errores de escritura. El resultado es algo como `Data Source=/data/.../tienda.oriondb;Mode=ReadWriteCreate`.
- **`DataSource`**: ruta del archivo `.oriondb`. Con `":memory:"` crea una base en memoria privada de esa conexión, que desaparece al cerrarla.
- **`Mode`**:
  - `ReadWriteCreate`: abre el archivo y, si no existe, lo crea. Es lo que se usa aquí.
  - `ReadWrite`: abre solo si existe.
  - `ReadOnly`: solo lectura.
  - `Memory`: base en memoria. Con `Cache = OrionDbCacheMode.Shared`, todas las conexiones del proceso con el mismo `DataSource` comparten la base mientras quede al menos una abierta.

Otras opciones de la cadena de conexión que puedes usar:

| Clave | Para qué sirve |
|---|---|
| `Password=...` | Cifra la base con AES-256 al crearla. Sin la contraseña no se puede abrir |
| `Synchronous=Full\|Normal\|Off` | Durabilidad. `Full` (por defecto) escribe a disco en cada commit |
| `Foreign Keys=True\|False` | Las llaves foráneas están **activas por defecto** |
| `Cache Size=2000` | Páginas que se guardan en memoria |
| `Default Timeout=30` | Segundos que espera si la base está ocupada |

### 4.2 Abrir una conexión: `OpenAsync`

```csharp
public async Task<OrionDbConnection> OpenAsync(CancellationToken ct = default)
{
    await EnsureCreatedAsync(ct).ConfigureAwait(false);
    return await OpenRawAsync(ct).ConfigureAwait(false);
}

private async Task<OrionDbConnection> OpenRawAsync(CancellationToken ct)
{
    var connection = new OrionDbConnection(_connectionString);
    try
    {
        await connection.OpenAsync(ct).ConfigureAwait(false);
        return connection;
    }
    catch
    {
        await connection.DisposeAsync().ConfigureAwait(false);
        throw;
    }
}
```

- **`new OrionDbConnection(cadena)`** crea la conexión y **`OpenAsync`** la abre. En OrionDB los métodos `Async` son asíncronos de verdad, no envuelven código síncrono, así que no bloquean la pantalla.
- Si `OpenAsync` falla (archivo dañado, contraseña incorrecta...), la conexión se libera antes de relanzar el error para no dejar nada abierto.
- **Una conexión por operación.** Cada método abre su conexión, la usa y la cierra con `await using`. Esto es barato en OrionDB: todas las conexiones del proceso al mismo archivo comparten una sola instancia del motor (caché, catálogo y WAL). Abrir una segunda conexión solo incrementa un contador, igual que el *connection pooling* de SQL Server. El archivo se libera cuando se cierra la última.
- `ConfigureAwait(false)` evita volver al hilo de la interfaz dentro de la capa de datos.

### 4.3 Crear el esquema una sola vez: `EnsureCreatedAsync`

```csharp
public async Task EnsureCreatedAsync(CancellationToken ct = default)
{
    if (_initialized) return;

    await _initGate.WaitAsync(ct).ConfigureAwait(false);
    try
    {
        if (_initialized) return;

        await using var connection = await OpenRawAsync(ct).ConfigureAwait(false);
        await using var tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
        foreach (var sql in Schema.Tables)
        {
            await ExecuteAsync(connection, tx, sql, ct).ConfigureAwait(false);
        }

        var categorias = Convert.ToInt64(await ScalarAsync(connection, tx, "SELECT COUNT(*) FROM categorias", ct).ConfigureAwait(false));
        if (categorias == 0)
        {
            foreach (var sql in Schema.SeedData)
            {
                await ExecuteAsync(connection, tx, sql, ct).ConfigureAwait(false);
            }
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);
        _initialized = true;
    }
    finally
    {
        _initGate.Release();
    }
}
```

Paso a paso:

1. **`_initGate`** es un `SemaphoreSlim(1, 1)`. Si dos pantallas piden datos a la vez la primera vez, solo una crea el esquema y la otra espera. La doble revisión de `_initialized` evita repetir el trabajo.
2. **`BeginTransactionAsync`** abre una transacción. Todo lo que sigue (crear tablas, índices y datos de ejemplo) se confirma junto con **`CommitAsync`**. Si algo falla, la transacción se descarta sola al salir del `await using` y la base no queda a medias.
3. Las sentencias usan `CREATE TABLE IF NOT EXISTS`, así que correrlas en cada arranque no hace daño.
4. Los datos de ejemplo solo se insertan si `categorias` está vacía.

Este método se llama desde el login (`LoginPage`) para que la base esté lista antes de entrar al menú. `OpenAsync` también lo llama, por si alguien pide datos antes.

### 4.4 Consultar: `QueryAsync`

```csharp
public async Task<List<T>> QueryAsync<T>(string sql, Func<DbDataReader, T> map,
    IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
{
    await using var connection = await OpenAsync(ct).ConfigureAwait(false);
    await using var command = CreateCommand(connection, null, sql, parameters);
    await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
    var result = new List<T>();
    while (await reader.ReadAsync(ct).ConfigureAwait(false))
    {
        result.Add(map(reader));
    }
    return result;
}
```

- **`ExecuteReaderAsync`** ejecuta un `SELECT` y devuelve un `OrionDbDataReader`.
- **`ReadAsync`** avanza fila por fila. Devuelve `false` cuando no hay más.
- **`map`** es una función que recibe el lector y crea un objeto. Cada repositorio tiene la suya (ver 6.2). Así `QueryAsync` sirve para cualquier tabla.
- Los tres `await using` cierran el lector, el comando y la conexión en orden inverso, incluso si hay un error.

### 4.5 Modificar: `ExecuteAsync`

```csharp
public async Task<int> ExecuteAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
{
    await using var connection = await OpenAsync(ct).ConfigureAwait(false);
    await using var command = CreateCommand(connection, null, sql, parameters);
    return await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
}
```

**`ExecuteNonQueryAsync`** ejecuta `INSERT`, `UPDATE` o `DELETE` y devuelve cuántas filas cambió. Fuera de una transacción explícita, cada sentencia se confirma sola (*autocommit*).

### 4.6 Un solo valor: `ScalarAsync`

```csharp
public async Task<object?> ScalarAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
{
    await using var connection = await OpenAsync(ct).ConfigureAwait(false);
    await using var command = CreateCommand(connection, null, sql, parameters);
    var value = await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
    return value is DBNull ? null : value;
}
```

**`ExecuteScalarAsync`** devuelve la primera columna de la primera fila. El ejemplo lo usa para `SELECT COUNT(*)` y, sobre todo, para `INSERT ... RETURNING id`, que devuelve el ID generado (ver 6.3). Un `NULL` de la base llega como `DBNull.Value`, y aquí se convierte en `null` de C#.

### 4.7 Comandos y parámetros: `CreateCommand`

```csharp
private static OrionDbCommand CreateCommand(OrionDbConnection connection, DbTransaction? tx, string sql,
    IReadOnlyDictionary<string, object?>? parameters)
{
    var command = connection.CreateCommand();
    command.CommandText = sql;
    command.Transaction = (OrionDbTransaction?)tx;
    if (parameters is not null)
    {
        foreach (var (name, value) in parameters)
        {
            command.Parameters.Add(new OrionDbParameter(name, value ?? DBNull.Value));
        }
    }
    return command;
}
```

- **`connection.CreateCommand()`** crea un `OrionDbCommand` ligado a la conexión.
- **`CommandText`** es el SQL.
- **`Transaction`**: si el comando corre dentro de una transacción, hay que asignarla (así lo hace `EnsureCreatedAsync`).
- **`new OrionDbParameter(nombre, valor)`** agrega un parámetro. En el SQL se escribe `@nombre` (también se acepta `:nombre`).
- **Nunca se pasa `null` de C#**: un valor vacío se manda como `DBNull.Value`, que es como ADO.NET representa `NULL`.

> **Siempre usa parámetros.** No armes el SQL concatenando lo que escribe el usuario (`"... WHERE nombre = '" + texto + "'"`). Con parámetros no hay inyección de SQL, las comillas y los acentos no dan problemas, y OrionDB reutiliza el plan de la consulta cuando solo cambian los valores.

El tipo del parámetro sale del valor de C#: `long` es INTEGER, `decimal` es DECIMAL, `string` es TEXT, `bool` es BOOLEAN, `DateTime` es DATETIME, y así con todos.

---

## 5. El esquema: `Schema.cs`

```sql
CREATE TABLE IF NOT EXISTS categorias (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre      VARCHAR(80) NOT NULL COLLATE ES_CI_AI UNIQUE,
    descripcion TEXT
)
```

- **`INTEGER PRIMARY KEY AUTOINCREMENT`**: OrionDB genera el ID. `AUTOINCREMENT` garantiza que un ID borrado no se reutilice.
- **`COLLATE ES_CI_AI`**: compara en español sin distinguir mayúsculas ni acentos. Junto con `UNIQUE`, impide crear "BEBIDAS" si ya existe "Bebidas". En `ES_CI_AI` la ñ sigue siendo distinta de la n.

```sql
CREATE TABLE IF NOT EXISTS clientes (
    ...
    limite_credito  DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (limite_credito >= 0),
    fecha_registro  DATETIME NOT NULL
)
```

- **`DECIMAL(18,2)`** guarda montos exactos como `decimal` de .NET, sin los errores de redondeo de `REAL`/`double`. Úsalo siempre para dinero.
- **`CHECK (limite_credito >= 0)`**: la base rechaza valores negativos aunque la pantalla no los valide.
- **`DATETIME`** se guarda en UTC.

```sql
CREATE TABLE IF NOT EXISTS productos (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    codigo        VARCHAR(30) NOT NULL UNIQUE,
    nombre        VARCHAR(120) NOT NULL COLLATE ES_CI_AI,
    categoria_id  INTEGER NOT NULL REFERENCES categorias(id) ON DELETE RESTRICT,
    proveedor_id  INTEGER REFERENCES proveedores(id) ON DELETE SET NULL,
    precio        DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (precio >= 0),
    existencia    INTEGER NOT NULL DEFAULT 0 CHECK (existencia >= 0),
    activo        BOOLEAN NOT NULL DEFAULT TRUE
)
```

Las **llaves foráneas** (`REFERENCES`) están activas por defecto en OrionDB:

- **`ON DELETE RESTRICT`**: no se puede borrar una categoría que tiene productos. OrionDB lanza un error y la app lo muestra.
- **`ON DELETE SET NULL`**: al borrar un proveedor, sus productos quedan con `proveedor_id = NULL` en vez de borrarse.
- También existe `ON DELETE CASCADE`, que borra las filas hijas.

```sql
CREATE INDEX IF NOT EXISTS ix_productos_categoria ON productos (categoria_id)
```

Los índices sobre las columnas de llave foránea aceleran los `JOIN` y la revisión que hace OrionDB al borrar una categoría o un proveedor.

**Datos de ejemplo**: `INSERT INTO ... VALUES (...), (...)` inserta varias filas en una sola sentencia. `NOW()` devuelve la fecha y hora actuales.

---

## 6. Los repositorios: el CRUD

`Data/Repositorios.cs` tiene un repositorio por tabla. Todos tienen la misma forma: `ListarAsync`, `GuardarAsync` y `EliminarAsync`, más un `Map` privado. Recibe la `Database` en el constructor primario de C# 12: `public sealed class CategoriasRepositorio(Database db)`.

### 6.1 Listar con búsqueda: `ListarAsync`

```csharp
public Task<List<Categoria>> ListarAsync(string? filtro = null) =>
    db.QueryAsync(
        Select + " WHERE @f IS NULL OR c.nombre LIKE @f COLLATE ES_CI_AI ORDER BY c.nombre",
        Map,
        Args(("@f", Like(filtro))));
```

- **Un solo SQL para "todo" y para "buscar"**: si no hay filtro, `@f` vale `NULL` y `@f IS NULL` es verdadero, así que salen todas las filas. Si hay filtro, se aplica el `LIKE`.
- **`Like(filtro)`** convierte "beb" en `%beb%` (contiene) o devuelve `null` si el texto está vacío.
- **`LIKE @f COLLATE ES_CI_AI`** hace que la búsqueda no distinga mayúsculas ni acentos: "jose" encuentra "José".

La consulta de categorías incluye una **subconsulta** que cuenta los productos de cada una:

```sql
SELECT c.id, c.nombre, c.descripcion,
       (SELECT COUNT(*) FROM productos p WHERE p.categoria_id = c.id) AS total
FROM categorias c
```

### 6.2 Convertir filas en objetos: `Map`

```csharp
private static Categoria Map(DbDataReader r) => new()
{
    Id = r.GetInt64(0),
    Nombre = r.GetString(1),
    Descripcion = r.IsDBNull(2) ? null : r.GetString(2),
    TotalProductos = r.GetInt64(3),
};
```

- Los números (`0`, `1`, `2`...) son la posición de la columna en el `SELECT`.
- **Antes de leer una columna que admite `NULL`, pregunta con `IsDBNull`.** Leer un `NULL` con `GetString` lanza un error.
- Usa el método que corresponde al tipo declarado de la columna:

| Tipo en OrionDB | Tipo en C# | Método del lector |
|---|---|---|
| `INTEGER` / `BIGINT` | `long` | `GetInt64` |
| `DECIMAL(p,s)` | `decimal` | `GetDecimal` |
| `TEXT` / `VARCHAR(n)` | `string` | `GetString` |
| `BOOLEAN` | `bool` | `GetBoolean` |
| `DATETIME` | `DateTime` (UTC) | `GetDateTime` |
| `REAL` | `double` | `GetDouble` |
| `DATE` | `DateOnly` | `GetFieldValue<DateOnly>` |
| `GUID` | `Guid` | `GetGuid` |
| `BLOB` | `byte[]` | `GetFieldValue<byte[]>` |

OrionDB tiene **tipado estricto**: cada columna guarda solo su tipo declarado, así que el método de lectura siempre coincide.

### 6.3 Crear o actualizar: `GuardarAsync`

```csharp
public async Task GuardarAsync(Categoria c)
{
    var args = Args(("@nombre", c.Nombre.Trim()), ("@descripcion", Blank(c.Descripcion)), ("@id", c.Id));
    if (c.Id == 0)
    {
        c.Id = Convert.ToInt64(await db.ScalarAsync(
            "INSERT INTO categorias (nombre, descripcion) VALUES (@nombre, @descripcion) RETURNING id", args));
    }
    else
    {
        await db.ExecuteAsync("UPDATE categorias SET nombre = @nombre, descripcion = @descripcion WHERE id = @id", args);
    }
}
```

- **`Id == 0`** significa registro nuevo; cualquier otro valor, uno existente.
- **`INSERT ... RETURNING id`** inserta y devuelve el ID generado en la misma sentencia. Se lee con `ScalarAsync` y se guarda en el objeto. Así no hace falta un segundo `SELECT`.
- **`UPDATE ... WHERE id = @id`** modifica la fila existente.
- Se pueden mandar parámetros de más (aquí `@id` en el `INSERT`): los que el SQL no usa se ignoran. Por eso un solo diccionario sirve para los dos casos.
- **`Blank(...)`** convierte un texto vacío en `NULL`, para no guardar cadenas vacías.

`ClientesRepositorio` muestra cómo pasar un `decimal` y una fecha:

```csharp
("@limite", c.LimiteCredito),                       // decimal → DECIMAL(18,2)
("@fecha", c.FechaRegistro.ToUniversalTime()),       // DateTime → DATETIME (siempre en UTC)
```

En `ProductosRepositorio`, el proveedor es opcional (`long?`). Si es `null`, `CreateCommand` lo convierte en `DBNull.Value` y la columna queda en `NULL`:

```csharp
("@proveedor", p.ProveedorId),   // long? → INTEGER o NULL
```

### 6.4 Borrar: `EliminarAsync`

```csharp
public Task<int> EliminarAsync(long id) =>
    db.ExecuteAsync("DELETE FROM categorias WHERE id = @id", Args(("@id", id)));
```

Devuelve cuántas filas borró. Si la fila tiene dependientes con `ON DELETE RESTRICT`, OrionDB lanza `ConstraintViolationException` y no borra nada (ver la sección 7).

### 6.5 Ayudas compartidas

```csharp
internal static Dictionary<string, object?> Args(params (string Name, object? Value)[] values) =>
    values.ToDictionary(v => v.Name, v => v.Value);

internal static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

internal static string? Like(string? filtro) => string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%";
```

`Args` permite escribir los parámetros en una línea: `Args(("@id", 5), ("@nombre", "Bebidas"))`.

### 6.6 JOIN: productos con su categoría y su proveedor

```sql
SELECT p.id, p.codigo, p.nombre, p.categoria_id, p.proveedor_id, p.precio, p.existencia, p.activo,
       c.nombre AS categoria, v.nombre AS proveedor
FROM productos p
INNER JOIN categorias c ON c.id = p.categoria_id
LEFT JOIN proveedores v ON v.id = p.proveedor_id
WHERE @f IS NULL OR p.nombre LIKE @f COLLATE ES_CI_AI OR p.codigo LIKE @f COLLATE ES_CI_AI OR c.nombre LIKE @f COLLATE ES_CI_AI
ORDER BY p.nombre
```

- **`INNER JOIN`** con categorías, porque todo producto tiene categoría.
- **`LEFT JOIN`** con proveedores, porque el proveedor es opcional. Si no tiene, `v.nombre` llega como `NULL` y `Map` lo lee con `IsDBNull`.

### 6.7 Totales para el menú: `ResumenRepositorio`

```csharp
var fila = await db.QueryAsync(
    """
    SELECT (SELECT COUNT(*) FROM categorias), (SELECT COUNT(*) FROM productos),
           (SELECT COUNT(*) FROM clientes), (SELECT COUNT(*) FROM proveedores)
    """,
    r => (r.GetInt64(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3)));
return fila[0];
```

Un `SELECT` sin `FROM` con cuatro subconsultas devuelve los cuatro totales en una sola fila y una sola ida a la base. `map` devuelve una tupla de C#.

---

## 7. Manejo de errores de OrionDB

Todos los errores del motor heredan de **`OrionDbException`** (que a su vez hereda de `System.Data.Common.DbException`):

| Excepción | Cuándo ocurre |
|---|---|
| `ConstraintViolationException` | Se viola `UNIQUE`, `CHECK`, `NOT NULL` o una llave foránea |
| `SqlException` | El SQL tiene un error. Trae `Line` y `Column` |
| `DatabaseLockedException` | Otro proceso tiene la base abierta para escribir |
| `CorruptDatabaseException` | El archivo está dañado o la contraseña no corresponde |

El ejemplo los atrapa en un solo lugar, `Services/Ui.cs`:

```csharp
public static async Task<bool> IntentarAsync(Page page, Func<Task> accion)
{
    try
    {
        await accion();
        return true;
    }
    catch (OrionDbException ex)
    {
        await page.DisplayAlertAsync("OrionDB", ex.Message, "Aceptar");
    }
    catch (Exception ex)
    {
        await page.DisplayAlertAsync("Error", ex.Message, "Aceptar");
    }
    return false;
}
```

Y las pantallas lo usan así:

```csharp
if (await Ui.IntentarAsync(this, () => _repo.EliminarAsync(c.Id)))
{
    await CargarAsync();   // solo recarga si no hubo error
}
```

Los mensajes de OrionDB ya vienen claros para el usuario, por eso se muestran tal cual. Por ejemplo:

- *No se puede borrar ni cambiar la llave de la fila de categorias: la referencian filas de productos (FOREIGN KEY productos (categoria_id)).*
- *Valor repetido en la tabla categorias para la restricción UNIQUE (nombre): (bebidas).*
- *La fila no cumple la restricción CHECK de la tabla productos: precio >= 0.*

La idea es **validar en dos niveles**: la pantalla revisa lo obvio (campos vacíos, números válidos) para dar un mensaje inmediato, y la base de datos garantiza las reglas aunque la pantalla falle u otro programa escriba en el archivo.

---

## 8. Las pantallas

### 8.1 Login: `LoginPage`

```csharp
private async void OnIngresar(object? sender, EventArgs e)
{
    if (!_auth.Ingresar(UsuarioEntry.Text, ClaveEntry.Text))
    {
        ErrorLabel.Text = "Usuario o contraseña incorrectos.";
        ErrorLabel.IsVisible = true;
        ClaveEntry.Text = string.Empty;
        return;
    }

    var ok = await Ui.IntentarAsync(this, () => ServiceLocator.Get<Database>().EnsureCreatedAsync());
    if (ok) App.MostrarMenu();
}
```

`AuthService.Ingresar` compara contra `admin`/`admin` (el usuario no distingue mayúsculas; la contraseña sí). Es un login de demostración. En una app real, guarda los usuarios en una tabla con la contraseña cifrada con un *hash* (por ejemplo PBKDF2) y nunca en texto plano. Después del login se crea la base y `App.MostrarMenu()` cambia la página de la ventana por el `AppShell`. `App.CerrarSesion()` vuelve al login.

### 8.2 Menú: `MenuPage`

`OnAppearing` se ejecuta cada vez que la pantalla aparece, así los totales siempre están al día:

```csharp
protected override async void OnAppearing()
{
    base.OnAppearing();
    await Ui.IntentarAsync(this, async () =>
    {
        var (categorias, productos, clientes, proveedores) = await _resumen.ContarAsync();
        CategoriasCount.Text = categorias.ToString();
        ...
    });
}
```

Cada cuadro usa `TapGestureRecognizer` con `CommandParameter` y navega con `Shell.Current.GoToAsync("//categorias")`.

### 8.3 Patrón de las listas (`CategoriasPage`, `ProductosPage`...)

```csharp
protected override async void OnAppearing()
{
    base.OnAppearing();
    await CargarAsync();      // al volver de editar, la lista se refresca sola
}

private Task CargarAsync() => Ui.IntentarAsync(this, async () =>
{
    Lista.ItemsSource = await _repo.ListarAsync(Buscar.Text);
    Refresh.IsRefreshing = false;
});

private async void OnBuscar(object? sender, TextChangedEventArgs e) => await CargarAsync();
```

- **`SearchBar`**: cada letra vuelve a consultar con el filtro. OrionDB reutiliza el plan del mismo SQL, solo cambia el parámetro.
- **`RefreshView`**: deslizar hacia abajo recarga.
- **`CollectionView`** con `x:DataType` para enlaces compilados (más rápidos).
- **Tocar una fila** abre el formulario con ese objeto:

```csharp
private async void OnEditar(object? sender, TappedEventArgs e)
{
    if (sender is BindableObject { BindingContext: Categoria c })
        await Navigation.PushAsync(new CategoriaEditPage(c));
}
```

- **Deslizar a la izquierda** (`SwipeView`) muestra *Eliminar*, que pide confirmación y llama a `EliminarAsync`.

### 8.4 Patrón de los formularios (`CategoriaEditPage`, `ProductoEditPage`...)

El constructor recibe el objeto (nuevo con `Id = 0`, o existente) y llena los campos:

```csharp
public ClienteEditPage(Cliente item)
{
    InitializeComponent();
    _item = item;
    Title = item.Id == 0 ? "Nuevo cliente" : "Editar cliente";
    EliminarButton.IsVisible = item.Id != 0;
    NombreEntry.Text = item.Nombre;
    LimiteEntry.Text = Ui.Texto(item.LimiteCredito);
    ...
}
```

Al guardar: validar, crear un objeto con los valores de la pantalla, guardar y volver:

```csharp
if (!Ui.TryDecimal(LimiteEntry.Text, out var limite) || limite < 0)
{
    await Ui.AvisoAsync(this, "El límite de crédito debe ser un número mayor o igual a 0.");
    return;
}

var editado = new Cliente { Id = _item.Id, Nombre = NombreEntry.Text, LimiteCredito = decimal.Round(limite, 2), ... };
if (await Ui.IntentarAsync(this, () => _repo.GuardarAsync(editado)))
{
    await Navigation.PopAsync();
}
```

- Se crea un objeto nuevo (`editado`) en vez de modificar `_item`. Si el guardado falla, la lista no queda mostrando datos que no se guardaron.
- **`Ui.TryDecimal`** acepta `1.5` y `1,5`, y usa `CultureInfo.InvariantCulture` para que el resultado no dependa del idioma del teléfono.

### 8.5 Llaves foráneas en la pantalla: los `Picker` de `ProductoEditPage`

```csharp
var categorias = await ServiceLocator.Get<CategoriasRepositorio>().ListarAsync();
var proveedores = await ServiceLocator.Get<ProveedoresRepositorio>().ListarAsync();
proveedores.Insert(0, SinProveedor);   // opción "(sin proveedor)" con Id = 0

CategoriaPicker.ItemsSource = categorias;
CategoriaPicker.SelectedItem = categorias.FirstOrDefault(c => c.Id == _item.CategoriaId);
ProveedorPicker.ItemsSource = proveedores;
ProveedorPicker.SelectedItem = proveedores.FirstOrDefault(p => p.Id == (_item.ProveedorId ?? 0));
```

- Las opciones de cada `Picker` salen de las otras tablas. El texto que se ve viene de `ToString()` en `Categoria` y `Proveedor`.
- Al guardar, se toma el `Id` del elemento elegido. "(sin proveedor)" se convierte en `null`:

```csharp
ProveedorId = proveedor is null || proveedor.Id == 0 ? null : proveedor.Id,
```

---

## 9. Receta: agregar un quinto CRUD

Por ejemplo, **Bodegas**:

1. **Esquema** (`Schema.cs`), agrega a `Tables`:
   ```csharp
   """
   CREATE TABLE IF NOT EXISTS bodegas (
       id        INTEGER PRIMARY KEY AUTOINCREMENT,
       nombre    VARCHAR(80) NOT NULL COLLATE ES_CI_AI UNIQUE,
       ubicacion TEXT
   )
   """,
   ```
   Como usa `IF NOT EXISTS`, la tabla se crea la próxima vez que abra la app, también en bases que ya existen.
2. **Modelo** (`Models/Entidades.cs`): `public sealed class Bodega { public long Id { get; set; } public string Nombre { get; set; } = ""; public string? Ubicacion { get; set; } }`.
3. **Repositorio** (`Data/Repositorios.cs`): copia `CategoriasRepositorio`, cambia el nombre de la tabla, las columnas y `Map`.
4. **Registro** (`MauiProgram.cs`): `builder.Services.AddSingleton<BodegasRepositorio>();`.
5. **Pantallas**: copia `CategoriasPage` y `CategoriaEditPage` y cámbiales el tipo.
6. **Menú** (`AppShell.xaml`):
   ```xml
   <FlyoutItem Title="Bodegas" Route="bodegas">
       <ShellContent ContentTemplate="{DataTemplate pages:BodegasPage}" />
   </FlyoutItem>
   ```

Para agregar una columna a una tabla que ya existe en los teléfonos, usa `ALTER TABLE productos ADD COLUMN ...`. OrionDB soporta `ALTER TABLE` completo (agregar, quitar y renombrar columnas, cambiar tipos y restricciones) dentro de una transacción.

---

## 10. Más allá del ejemplo

**Cifrar la base** (AES-256, gratis): agrega la contraseña al crear la cadena de conexión.

```csharp
_connectionString = new OrionDbConnectionStringBuilder
{
    DataSource = path,
    Mode = OrionDbOpenMode.ReadWriteCreate,
    Password = claveDelUsuario,
}.ConnectionString;
```

La contraseña nunca se guarda en el archivo. Para cambiarla o quitarla: `PRAGMA rekey = 'nueva'` (o `''` para quitarla).

**Transacción con varias operaciones** (todo o nada), por ejemplo una venta que descuenta existencia:

```csharp
await using var cn = await db.OpenAsync();
await using var tx = await cn.BeginTransactionAsync();
try
{
    await using (var cmd = cn.CreateCommand())
    {
        cmd.Transaction = (OrionDbTransaction)tx;
        cmd.CommandText = "UPDATE productos SET existencia = existencia - @cant WHERE id = @id";
        cmd.Parameters.Add(new OrionDbParameter("@cant", 2L));
        cmd.Parameters.Add(new OrionDbParameter("@id", 1L));
        await cmd.ExecuteNonQueryAsync();
    }
    // ...más comandos con la misma transacción...
    await tx.CommitAsync();
}
catch
{
    await tx.RollbackAsync();
    throw;
}
```

Si la existencia quedara negativa, el `CHECK (existencia >= 0)` lanza un error y el `RollbackAsync` deshace todo.

**Base en memoria para pruebas unitarias**: se comporta igual que la de archivo, con el mismo SQL. Como `Database` abre una conexión por operación, usa una base compartida por nombre y mantén una conexión abierta durante la prueba para que no desaparezca:

```csharp
var cadena = "Data Source=prueba1;Mode=Memory;Cache=Shared";
await using var ancla = new OrionDbConnection(cadena);
await ancla.OpenAsync();   // mientras esta conexión siga abierta, la base existe
// ...las demás conexiones con la misma cadena ven los mismos datos...
```

**Dapper**: `OrionDbConnection` es una `DbConnection` normal, así que Dapper funciona directamente: `cn.QueryAsync<Categoria>("SELECT id AS Id, nombre AS Nombre FROM categorias")`.

**Respaldo**: `VACUUM INTO '/ruta/respaldo.oriondb'` guarda una copia consistente aunque la app esté usando la base.
