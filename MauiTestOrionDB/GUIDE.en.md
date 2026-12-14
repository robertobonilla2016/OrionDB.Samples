[Español](GUIA.md) · **English**

# Code guide: how the MauiTestOrionDB sample uses OrionDB

This guide walks through the sample's C# code, file by file and method by method. It explains what each piece does, why it is written that way and how to reuse it in your own app. Every snippet is the real code in this repository. Identifiers and SQL are in Spanish because the sample app is in Spanish; the comments below translate them.

## Contents

1. [How it is organized](#1-how-it-is-organized)
2. [Adding OrionDB to the project](#2-adding-oriondb-to-the-project)
3. [Service registration: `MauiProgram.cs`](#3-service-registration-mauiprogramcs)
4. [The `Database` class: connections and commands](#4-the-database-class-connections-and-commands)
5. [The schema: `Schema.cs`](#5-the-schema-schemacs)
6. [The repositories: the CRUD](#6-the-repositories-the-crud)
7. [Handling OrionDB errors](#7-handling-oriondb-errors)
8. [The screens](#8-the-screens)
9. [Recipe: adding a fifth CRUD](#9-recipe-adding-a-fifth-crud)
10. [Beyond the sample](#10-beyond-the-sample)

Glossary of names used in the code: *categorías* = categories, *productos* = products, *clientes* = customers, *proveedores* = suppliers, *Listar* = list, *Guardar* = save, *Eliminar* = delete, *Buscar* = search.

---

## 1. How it is organized

```
src/MauiTestOrionDB/
├── MauiProgram.cs           startup: registers the database and the repositories
├── App.xaml.cs              switches between login and the menu
├── AppShell.xaml            side menu with the 4 catalogs
├── Data/
│   ├── Database.cs          the ONLY class that talks to OrionDB (OrionDbConnection, OrionDbCommand...)
│   ├── Schema.cs            CREATE TABLE + sample data
│   └── Repositorios.cs      one repository per table: ListarAsync, GuardarAsync, EliminarAsync
├── Models/Entidades.cs      Categoria, Producto, Cliente, Proveedor (plain classes)
├── Services/
│   ├── AuthService.cs       fixed admin/admin login + ServiceLocator
│   └── Ui.cs                messages, confirmations and number parsing
└── Pages/                   Login, Menu, and a list + a form for each table
```

Every operation follows the same path:

```
Page (XAML + code-behind)  →  Repository (SQL for one table)  →  Database (ADO.NET)  →  OrionDB  →  tienda.oriondb
```

- **Pages** never write SQL: they only call `ListarAsync`, `GuardarAsync` and `EliminarAsync`.
- **Repositories** hold the SQL and turn rows into objects.
- **`Database`** is the only class that uses OrionDB's ADO.NET provider (namespace `OrionDB.Data`). If you ever switch engines, only that class changes.

OrionDB is a standard **ADO.NET** provider: its classes derive from `System.Data.Common` (`DbConnection`, `DbCommand`, `DbDataReader`...). If you have used SQL Server or SQLite from C#, all of this will look familiar.

---

## 2. Adding OrionDB to the project

In the `.csproj`:

```xml
<PackageReference Include="OrionDB.Data" Version="1.0.0" />
```

The package contains a single DLL, `OrionDB.dll`, with no native binaries. That is why it behaves the same on Android, Windows, Linux and macOS, and it supports trimming and Native AOT.

Until the package is on nuget.org, this sample takes it from the `nuget-local` folder, declared in `nuget.config`:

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

`packageSourceMapping` forces everything starting with `OrionDB.` to come from the local folder and everything else from nuget.org. Once the package is published, delete the `oriondb-local` source and the folder; the code does not change.

---

## 3. Service registration: `MauiProgram.cs`

```csharp
var espanol = new System.Globalization.CultureInfo("es-SV");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = espanol;
System.Globalization.CultureInfo.CurrentUICulture = espanol;
```

OrionDB ships its messages in Spanish and English and picks one from `CultureInfo.CurrentUICulture`. The app is in Spanish, so the UI culture is fixed to Spanish and OrionDB's error messages match the app even on a phone set to English. `DefaultThreadCurrentUICulture` also applies it to the threads where `async` operations finish. For an English app, use `"en-US"` instead.

```csharp
builder.Services.AddSingleton(_ => new Database(Path.Combine(FileSystem.AppDataDirectory, "tienda.oriondb")));
builder.Services.AddSingleton<CategoriasRepositorio>();
builder.Services.AddSingleton<ProveedoresRepositorio>();
builder.Services.AddSingleton<ClientesRepositorio>();
builder.Services.AddSingleton<ProductosRepositorio>();
builder.Services.AddSingleton<ResumenRepositorio>();
builder.Services.AddSingleton<AuthService>();
```

- **`FileSystem.AppDataDirectory`** is the app's private folder. On Android it is `/data/data/<package>/files`. OrionDB never guesses paths: it receives the full file path you give it.
- Everything is a **singleton**: one `Database` and one repository of each kind for the whole app. That is safe because none of these classes keeps a connection open (see section 4).

```csharp
var app = builder.Build();
ServiceLocator.Provider = app.Services;
```

`ServiceLocator` (in `Services/AuthService.cs`) keeps the container so pages can ask for services with `ServiceLocator.Get<T>()`:

```csharp
public static class ServiceLocator
{
    public static IServiceProvider Provider { get; set; } = default!;
    public static T Get<T>() where T : notnull => Provider.GetRequiredService<T>();
}
```

---

## 4. The `Database` class: connections and commands

`Data/Database.cs` is the heart of the sample and the only class that uses `OrionDB.Data` directly.

### 4.1 Constructor and connection string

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

- **`OrionDbConnectionStringBuilder`** builds the connection string without typos. The result looks like `Data Source=/data/.../tienda.oriondb;Mode=ReadWriteCreate`.
- **`DataSource`**: path of the `.oriondb` file. `":memory:"` creates an in-memory database private to that connection, gone when it closes.
- **`Mode`**:
  - `ReadWriteCreate`: opens the file and creates it if missing. Used here.
  - `ReadWrite`: opens only if it exists.
  - `ReadOnly`: read only.
  - `Memory`: in-memory database. With `Cache = OrionDbCacheMode.Shared`, every connection in the process with the same `DataSource` shares it while at least one stays open.

Other connection string options you can use:

| Key | Purpose |
|---|---|
| `Password=...` | Encrypts the database with AES-256 when it is created. It cannot be opened without the password |
| `Synchronous=Full\|Normal\|Off` | Durability. `Full` (default) flushes to disk on every commit |
| `Foreign Keys=True\|False` | Foreign keys are **on by default** |
| `Cache Size=2000` | Pages kept in memory |
| `Default Timeout=30` | Seconds to wait while the database is busy |

### 4.2 Opening a connection: `OpenAsync`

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

- **`new OrionDbConnection(connectionString)`** creates the connection and **`OpenAsync`** opens it. OrionDB's `Async` methods are truly asynchronous (they do not wrap synchronous code), so they never block the UI.
- If `OpenAsync` fails (damaged file, wrong password...), the connection is disposed before rethrowing, so nothing is left open.
- **One connection per operation.** Each method opens its connection, uses it and closes it with `await using`. This is cheap in OrionDB: every connection in the process to the same file shares a single engine instance (cache, catalog and WAL). Opening another connection just increments a counter, like SQL Server's connection pooling. The file is released when the last one closes.
- `ConfigureAwait(false)` avoids hopping back to the UI thread inside the data layer.

### 4.3 Creating the schema once: `EnsureCreatedAsync`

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

Step by step:

1. **`_initGate`** is a `SemaphoreSlim(1, 1)`. If two screens ask for data at the same time on first run, only one creates the schema and the other waits. Checking `_initialized` twice avoids repeating the work.
2. **`BeginTransactionAsync`** starts a transaction. Everything that follows (tables, indexes, sample data) is committed together by **`CommitAsync`**. If anything fails, the transaction is discarded when the `await using` ends and the database is never left half-built.
3. The statements use `CREATE TABLE IF NOT EXISTS`, so running them on every start is harmless.
4. Sample data is inserted only when `categorias` is empty.

The login page (`LoginPage`) calls this method so the database is ready before the menu opens. `OpenAsync` calls it too, in case data is requested earlier.

### 4.4 Querying: `QueryAsync`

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

- **`ExecuteReaderAsync`** runs a `SELECT` and returns an `OrionDbDataReader`.
- **`ReadAsync`** moves to the next row and returns `false` when there are no more.
- **`map`** is a function that receives the reader and builds an object. Each repository has its own (see 6.2), so `QueryAsync` works for any table.
- The three `await using` close the reader, the command and the connection in reverse order, even on errors.

### 4.5 Changing data: `ExecuteAsync`

```csharp
public async Task<int> ExecuteAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
{
    await using var connection = await OpenAsync(ct).ConfigureAwait(false);
    await using var command = CreateCommand(connection, null, sql, parameters);
    return await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
}
```

**`ExecuteNonQueryAsync`** runs `INSERT`, `UPDATE` or `DELETE` and returns the number of rows changed. Outside an explicit transaction, each statement commits on its own (autocommit).

### 4.6 A single value: `ScalarAsync`

```csharp
public async Task<object?> ScalarAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
{
    await using var connection = await OpenAsync(ct).ConfigureAwait(false);
    await using var command = CreateCommand(connection, null, sql, parameters);
    var value = await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
    return value is DBNull ? null : value;
}
```

**`ExecuteScalarAsync`** returns the first column of the first row. The sample uses it for `SELECT COUNT(*)` and, above all, for `INSERT ... RETURNING id`, which returns the generated ID (see 6.3). A database `NULL` arrives as `DBNull.Value` and is turned into a C# `null` here.

### 4.7 Commands and parameters: `CreateCommand`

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

- **`connection.CreateCommand()`** creates an `OrionDbCommand` bound to the connection.
- **`CommandText`** is the SQL.
- **`Transaction`**: a command that runs inside a transaction must be given it (as `EnsureCreatedAsync` does).
- **`new OrionDbParameter(name, value)`** adds a parameter. In SQL it is written `@name` (`:name` also works).
- **A C# `null` is never passed**: an empty value is sent as `DBNull.Value`, which is how ADO.NET represents `NULL`.

> **Always use parameters.** Never build SQL by concatenating user input (`"... WHERE nombre = '" + text + "'"`). Parameters prevent SQL injection, handle quotes and accents correctly, and let OrionDB reuse the query plan when only the values change.

The parameter type comes from the C# value: `long` is INTEGER, `decimal` is DECIMAL, `string` is TEXT, `bool` is BOOLEAN, `DateTime` is DATETIME, and so on.

---

## 5. The schema: `Schema.cs`

```sql
CREATE TABLE IF NOT EXISTS categorias (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre      VARCHAR(80) NOT NULL COLLATE ES_CI_AI UNIQUE,
    descripcion TEXT
)
```

- **`INTEGER PRIMARY KEY AUTOINCREMENT`**: OrionDB generates the ID. `AUTOINCREMENT` guarantees a deleted ID is never reused.
- **`COLLATE ES_CI_AI`**: Spanish comparison, case- and accent-insensitive. Together with `UNIQUE`, it prevents creating "BEBIDAS" when "Bebidas" exists. In `ES_CI_AI`, ñ is still a different letter from n.

```sql
CREATE TABLE IF NOT EXISTS clientes (
    ...
    limite_credito  DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (limite_credito >= 0),
    fecha_registro  DATETIME NOT NULL
)
```

- **`DECIMAL(18,2)`** stores exact amounts as .NET `decimal`, without the rounding errors of `REAL`/`double`. Always use it for money.
- **`CHECK (limite_credito >= 0)`**: the database rejects negative values even if the screen does not check them.
- **`DATETIME`** is stored in UTC.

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

**Foreign keys** (`REFERENCES`) are enforced by default in OrionDB:

- **`ON DELETE RESTRICT`**: a category that has products cannot be deleted. OrionDB raises an error and the app shows it.
- **`ON DELETE SET NULL`**: when a supplier is deleted, its products keep existing with `proveedor_id = NULL`.
- `ON DELETE CASCADE` is also available; it deletes the child rows.

```sql
CREATE INDEX IF NOT EXISTS ix_productos_categoria ON productos (categoria_id)
```

Indexes on foreign key columns speed up `JOIN`s and the check OrionDB runs when a category or supplier is deleted.

**Sample data**: `INSERT INTO ... VALUES (...), (...)` inserts several rows in one statement. `NOW()` returns the current date and time.

---

## 6. The repositories: the CRUD

`Data/Repositorios.cs` has one repository per table. All have the same shape: `ListarAsync` (list), `GuardarAsync` (save) and `EliminarAsync` (delete), plus a private `Map`. Each receives the `Database` through a C# 12 primary constructor: `public sealed class CategoriasRepositorio(Database db)`.

### 6.1 Listing with search: `ListarAsync`

```csharp
public Task<List<Categoria>> ListarAsync(string? filtro = null) =>
    db.QueryAsync(
        Select + " WHERE @f IS NULL OR c.nombre LIKE @f COLLATE ES_CI_AI ORDER BY c.nombre",
        Map,
        Args(("@f", Like(filtro))));
```

- **One SQL statement for both "all" and "search"**: with no filter, `@f` is `NULL`, `@f IS NULL` is true and every row is returned. With a filter, the `LIKE` applies.
- **`Like(filtro)`** turns "beb" into `%beb%` (contains), or returns `null` when the text is empty.
- **`LIKE @f COLLATE ES_CI_AI`** makes the search case- and accent-insensitive: "jose" finds "José".

The categories query includes a **subquery** that counts the products of each category:

```sql
SELECT c.id, c.nombre, c.descripcion,
       (SELECT COUNT(*) FROM productos p WHERE p.categoria_id = c.id) AS total
FROM categorias c
```

### 6.2 Turning rows into objects: `Map`

```csharp
private static Categoria Map(DbDataReader r) => new()
{
    Id = r.GetInt64(0),
    Nombre = r.GetString(1),
    Descripcion = r.IsDBNull(2) ? null : r.GetString(2),
    TotalProductos = r.GetInt64(3),
};
```

- The numbers (`0`, `1`, `2`...) are the column positions in the `SELECT`.
- **Before reading a column that allows `NULL`, check it with `IsDBNull`.** Reading a `NULL` with `GetString` throws.
- Use the getter that matches the column's declared type:

| OrionDB type | C# type | Reader method |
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

OrionDB is **strictly typed**: each column stores only its declared type, so the getter always matches.

### 6.3 Create or update: `GuardarAsync`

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

- **`Id == 0`** means a new record; any other value, an existing one.
- **`INSERT ... RETURNING id`** inserts and returns the generated ID in the same statement. It is read with `ScalarAsync` and stored in the object, so no second `SELECT` is needed.
- **`UPDATE ... WHERE id = @id`** changes the existing row.
- Extra parameters are allowed (here `@id` in the `INSERT`): those the SQL does not use are ignored, so one dictionary serves both cases.
- **`Blank(...)`** turns empty text into `NULL` so empty strings are not stored.

`ClientesRepositorio` shows how to pass a `decimal` and a date:

```csharp
("@limite", c.LimiteCredito),                       // decimal → DECIMAL(18,2)
("@fecha", c.FechaRegistro.ToUniversalTime()),       // DateTime → DATETIME (always UTC)
```

In `ProductosRepositorio` the supplier is optional (`long?`). When it is `null`, `CreateCommand` turns it into `DBNull.Value` and the column stays `NULL`:

```csharp
("@proveedor", p.ProveedorId),   // long? → INTEGER or NULL
```

### 6.4 Deleting: `EliminarAsync`

```csharp
public Task<int> EliminarAsync(long id) =>
    db.ExecuteAsync("DELETE FROM categorias WHERE id = @id", Args(("@id", id)));
```

Returns how many rows were deleted. If the row has dependants with `ON DELETE RESTRICT`, OrionDB throws `ConstraintViolationException` and deletes nothing (see section 7).

### 6.5 Shared helpers

```csharp
internal static Dictionary<string, object?> Args(params (string Name, object? Value)[] values) =>
    values.ToDictionary(v => v.Name, v => v.Value);

internal static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

internal static string? Like(string? filtro) => string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%";
```

`Args` lets you write parameters on one line: `Args(("@id", 5), ("@nombre", "Bebidas"))`.

### 6.6 JOIN: products with their category and supplier

```sql
SELECT p.id, p.codigo, p.nombre, p.categoria_id, p.proveedor_id, p.precio, p.existencia, p.activo,
       c.nombre AS categoria, v.nombre AS proveedor
FROM productos p
INNER JOIN categorias c ON c.id = p.categoria_id
LEFT JOIN proveedores v ON v.id = p.proveedor_id
WHERE @f IS NULL OR p.nombre LIKE @f COLLATE ES_CI_AI OR p.codigo LIKE @f COLLATE ES_CI_AI OR c.nombre LIKE @f COLLATE ES_CI_AI
ORDER BY p.nombre
```

- **`INNER JOIN`** with categories, because every product has one.
- **`LEFT JOIN`** with suppliers, because the supplier is optional. Without one, `v.nombre` arrives as `NULL` and `Map` reads it with `IsDBNull`.

### 6.7 Menu totals: `ResumenRepositorio`

```csharp
var fila = await db.QueryAsync(
    """
    SELECT (SELECT COUNT(*) FROM categorias), (SELECT COUNT(*) FROM productos),
           (SELECT COUNT(*) FROM clientes), (SELECT COUNT(*) FROM proveedores)
    """,
    r => (r.GetInt64(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3)));
return fila[0];
```

A `SELECT` without `FROM` and four subqueries returns the four totals in one row and one round trip. `map` returns a C# tuple.

---

## 7. Handling OrionDB errors

Every engine error derives from **`OrionDbException`** (which derives from `System.Data.Common.DbException`):

| Exception | When |
|---|---|
| `ConstraintViolationException` | A `UNIQUE`, `CHECK`, `NOT NULL` or foreign key rule is broken |
| `SqlException` | The SQL has an error. Includes `Line` and `Column` |
| `DatabaseLockedException` | Another process has the database open for writing |
| `CorruptDatabaseException` | The file is damaged or the password does not match |

The sample catches them in one place, `Services/Ui.cs`:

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

Screens use it like this:

```csharp
if (await Ui.IntentarAsync(this, () => _repo.EliminarAsync(c.Id)))
{
    await CargarAsync();   // reload only if there was no error
}
```

OrionDB messages are already written for end users, so they are shown as they are. For example (English UI culture):

- *The key of the row in categorias cannot be deleted or changed: rows of productos reference it (FOREIGN KEY productos (categoria_id)).*
- *Duplicate value in table categorias for the UNIQUE constraint (nombre): (BEBIDAS).*

The idea is **two levels of validation**: the screen checks the obvious (empty fields, valid numbers) to give instant feedback, and the database guarantees the rules even if the screen misses something or another program writes to the file.

---

## 8. The screens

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

`AuthService.Ingresar` compares against `admin`/`admin` (the user name is case-insensitive; the password is not). It is a demo login. In a real app, keep users in a table with a hashed password (for example PBKDF2), never plain text. After login the database is created and `App.MostrarMenu()` replaces the window's page with the `AppShell`. `App.CerrarSesion()` goes back to the login.

### 8.2 Menu: `MenuPage`

`OnAppearing` runs every time the screen appears, so the totals are always current:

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

Each tile uses a `TapGestureRecognizer` with a `CommandParameter` and navigates with `Shell.Current.GoToAsync("//categorias")`.

### 8.3 The list pattern (`CategoriasPage`, `ProductosPage`...)

```csharp
protected override async void OnAppearing()
{
    base.OnAppearing();
    await CargarAsync();      // coming back from the form refreshes the list
}

private Task CargarAsync() => Ui.IntentarAsync(this, async () =>
{
    Lista.ItemsSource = await _repo.ListarAsync(Buscar.Text);
    Refresh.IsRefreshing = false;
});

private async void OnBuscar(object? sender, TextChangedEventArgs e) => await CargarAsync();
```

- **`SearchBar`**: each keystroke queries again with the filter. OrionDB reuses the plan of the same SQL; only the parameter changes.
- **`RefreshView`**: pull down to reload.
- **`CollectionView`** with `x:DataType` for compiled (faster) bindings.
- **Tapping a row** opens the form with that object:

```csharp
private async void OnEditar(object? sender, TappedEventArgs e)
{
    if (sender is BindableObject { BindingContext: Categoria c })
        await Navigation.PushAsync(new CategoriaEditPage(c));
}
```

- **Swiping left** (`SwipeView`) shows *Eliminar*, which asks for confirmation and calls `EliminarAsync`.

### 8.4 The form pattern (`CategoriaEditPage`, `ProductoEditPage`...)

The constructor receives the object (new with `Id = 0`, or existing) and fills the fields:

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

On save: validate, build an object from the screen values, save and go back:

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

- A new object (`editado`) is built instead of changing `_item`. If saving fails, the list does not end up showing unsaved data.
- **`Ui.TryDecimal`** accepts `1.5` and `1,5` and uses `CultureInfo.InvariantCulture`, so the result does not depend on the phone's language.

### 8.5 Foreign keys on screen: the `Picker`s in `ProductoEditPage`

```csharp
var categorias = await ServiceLocator.Get<CategoriasRepositorio>().ListarAsync();
var proveedores = await ServiceLocator.Get<ProveedoresRepositorio>().ListarAsync();
proveedores.Insert(0, SinProveedor);   // "(sin proveedor)" option with Id = 0

CategoriaPicker.ItemsSource = categorias;
CategoriaPicker.SelectedItem = categorias.FirstOrDefault(c => c.Id == _item.CategoriaId);
ProveedorPicker.ItemsSource = proveedores;
ProveedorPicker.SelectedItem = proveedores.FirstOrDefault(p => p.Id == (_item.ProveedorId ?? 0));
```

- Each `Picker`'s options come from the other tables. The displayed text comes from `ToString()` in `Categoria` and `Proveedor`.
- On save, the selected item's `Id` is used. "(sin proveedor)" (no supplier) becomes `null`:

```csharp
ProveedorId = proveedor is null || proveedor.Id == 0 ? null : proveedor.Id,
```

---

## 9. Recipe: adding a fifth CRUD

For example, **Bodegas** (warehouses):

1. **Schema** (`Schema.cs`), add to `Tables`:
   ```csharp
   """
   CREATE TABLE IF NOT EXISTS bodegas (
       id        INTEGER PRIMARY KEY AUTOINCREMENT,
       nombre    VARCHAR(80) NOT NULL COLLATE ES_CI_AI UNIQUE,
       ubicacion TEXT
   )
   """,
   ```
   Because it uses `IF NOT EXISTS`, the table is created the next time the app opens, including on existing databases.
2. **Model** (`Models/Entidades.cs`): `public sealed class Bodega { public long Id { get; set; } public string Nombre { get; set; } = ""; public string? Ubicacion { get; set; } }`.
3. **Repository** (`Data/Repositorios.cs`): copy `CategoriasRepositorio` and change the table name, columns and `Map`.
4. **Registration** (`MauiProgram.cs`): `builder.Services.AddSingleton<BodegasRepositorio>();`.
5. **Screens**: copy `CategoriasPage` and `CategoriaEditPage` and change the type.
6. **Menu** (`AppShell.xaml`):
   ```xml
   <FlyoutItem Title="Bodegas" Route="bodegas">
       <ShellContent ContentTemplate="{DataTemplate pages:BodegasPage}" />
   </FlyoutItem>
   ```

To add a column to a table that already exists on users' phones, use `ALTER TABLE productos ADD COLUMN ...`. OrionDB supports full `ALTER TABLE` (add, drop and rename columns, change types and constraints) inside a transaction.

---

## 10. Beyond the sample

**Encrypting the database** (AES-256, free): add the password when building the connection string.

```csharp
_connectionString = new OrionDbConnectionStringBuilder
{
    DataSource = path,
    Mode = OrionDbOpenMode.ReadWriteCreate,
    Password = userPassword,
}.ConnectionString;
```

The password is never stored in the file. To change or remove it: `PRAGMA rekey = 'new'` (or `''` to remove it).

**A transaction with several operations** (all or nothing), for example a sale that reduces stock:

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
    // ...more commands with the same transaction...
    await tx.CommitAsync();
}
catch
{
    await tx.RollbackAsync();
    throw;
}
```

If stock would go negative, `CHECK (existencia >= 0)` raises an error and `RollbackAsync` undoes everything.

**In-memory database for unit tests**: it behaves exactly like a file database, with the same SQL. Because `Database` opens one connection per operation, use a named shared database and keep one connection open during the test so it does not disappear:

```csharp
var connectionString = "Data Source=test1;Mode=Memory;Cache=Shared";
await using var anchor = new OrionDbConnection(connectionString);
await anchor.OpenAsync();   // the database exists while this connection is open
// ...other connections with the same string see the same data...
```

**Dapper**: `OrionDbConnection` is a regular `DbConnection`, so Dapper works directly: `cn.QueryAsync<Categoria>("SELECT id AS Id, nombre AS Nombre FROM categorias")`.

**Backup**: `VACUUM INTO '/path/backup.oriondb'` writes a consistent copy even while the app is using the database.
