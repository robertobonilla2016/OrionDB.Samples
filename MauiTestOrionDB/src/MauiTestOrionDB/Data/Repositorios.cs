using System.Data.Common;
using MauiTestOrionDB.Models;

namespace MauiTestOrionDB.Data;

/// <summary>CRUD de categorías.</summary>
public sealed class CategoriasRepositorio(Database db)
{
    private const string Select = """
        SELECT c.id, c.nombre, c.descripcion,
               (SELECT COUNT(*) FROM productos p WHERE p.categoria_id = c.id) AS total
        FROM categorias c
        """;

    public Task<List<Categoria>> ListarAsync(string? filtro = null) =>
        db.QueryAsync(
            Select + " WHERE @f IS NULL OR c.nombre LIKE @f COLLATE ES_CI_AI ORDER BY c.nombre",
            Map,
            Args(("@f", Like(filtro))));

    public async Task GuardarAsync(Categoria c)
    {
        var args = Args(("@nombre", c.Nombre.Trim()), ("@descripcion", Blank(c.Descripcion)), ("@id", c.Id));
        if (c.Id == 0)
        {
            c.Id = Convert.ToInt64(await db.ScalarAsync("INSERT INTO categorias (nombre, descripcion) VALUES (@nombre, @descripcion) RETURNING id", args));
        }
        else
        {
            await db.ExecuteAsync("UPDATE categorias SET nombre = @nombre, descripcion = @descripcion WHERE id = @id", args);
        }
    }

    public Task<int> EliminarAsync(long id) => db.ExecuteAsync("DELETE FROM categorias WHERE id = @id", Args(("@id", id)));

    private static Categoria Map(DbDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = r.GetString(1),
        Descripcion = r.IsDBNull(2) ? null : r.GetString(2),
        TotalProductos = r.GetInt64(3),
    };

    internal static Dictionary<string, object?> Args(params (string Name, object? Value)[] values) =>
        values.ToDictionary(v => v.Name, v => v.Value);

    /// <summary>Texto vacío → NULL.</summary>
    internal static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>Patrón LIKE "contiene", o NULL si no hay filtro.</summary>
    internal static string? Like(string? filtro) => string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%";
}

/// <summary>CRUD de proveedores.</summary>
public sealed class ProveedoresRepositorio(Database db)
{
    public Task<List<Proveedor>> ListarAsync(string? filtro = null) =>
        db.QueryAsync(
            """
            SELECT id, nombre, contacto, telefono, email, activo FROM proveedores
            WHERE @f IS NULL OR nombre LIKE @f COLLATE ES_CI_AI OR contacto LIKE @f COLLATE ES_CI_AI
            ORDER BY nombre
            """,
            Map,
            CategoriasRepositorio.Args(("@f", CategoriasRepositorio.Like(filtro))));

    public async Task GuardarAsync(Proveedor p)
    {
        var args = CategoriasRepositorio.Args(
            ("@id", p.Id),
            ("@nombre", p.Nombre.Trim()),
            ("@contacto", CategoriasRepositorio.Blank(p.Contacto)),
            ("@telefono", CategoriasRepositorio.Blank(p.Telefono)),
            ("@email", CategoriasRepositorio.Blank(p.Email)),
            ("@activo", p.Activo));
        if (p.Id == 0)
        {
            p.Id = Convert.ToInt64(await db.ScalarAsync(
                "INSERT INTO proveedores (nombre, contacto, telefono, email, activo) VALUES (@nombre, @contacto, @telefono, @email, @activo) RETURNING id",
                args));
        }
        else
        {
            await db.ExecuteAsync(
                "UPDATE proveedores SET nombre = @nombre, contacto = @contacto, telefono = @telefono, email = @email, activo = @activo WHERE id = @id",
                args);
        }
    }

    public Task<int> EliminarAsync(long id) =>
        db.ExecuteAsync("DELETE FROM proveedores WHERE id = @id", CategoriasRepositorio.Args(("@id", id)));

    private static Proveedor Map(DbDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = r.GetString(1),
        Contacto = r.IsDBNull(2) ? null : r.GetString(2),
        Telefono = r.IsDBNull(3) ? null : r.GetString(3),
        Email = r.IsDBNull(4) ? null : r.GetString(4),
        Activo = r.GetBoolean(5),
    };
}

/// <summary>CRUD de clientes.</summary>
public sealed class ClientesRepositorio(Database db)
{
    public Task<List<Cliente>> ListarAsync(string? filtro = null) =>
        db.QueryAsync(
            """
            SELECT id, nombre, documento, telefono, email, direccion, limite_credito, fecha_registro FROM clientes
            WHERE @f IS NULL OR nombre LIKE @f COLLATE ES_CI_AI OR documento LIKE @f COLLATE ES_CI_AI
            ORDER BY nombre
            """,
            Map,
            CategoriasRepositorio.Args(("@f", CategoriasRepositorio.Like(filtro))));

    public async Task GuardarAsync(Cliente c)
    {
        var args = CategoriasRepositorio.Args(
            ("@id", c.Id),
            ("@nombre", c.Nombre.Trim()),
            ("@documento", CategoriasRepositorio.Blank(c.Documento)),
            ("@telefono", CategoriasRepositorio.Blank(c.Telefono)),
            ("@email", CategoriasRepositorio.Blank(c.Email)),
            ("@direccion", CategoriasRepositorio.Blank(c.Direccion)),
            ("@limite", c.LimiteCredito),
            ("@fecha", c.FechaRegistro.ToUniversalTime()));
        if (c.Id == 0)
        {
            c.Id = Convert.ToInt64(await db.ScalarAsync(
                """
                INSERT INTO clientes (nombre, documento, telefono, email, direccion, limite_credito, fecha_registro)
                VALUES (@nombre, @documento, @telefono, @email, @direccion, @limite, @fecha) RETURNING id
                """,
                args));
        }
        else
        {
            await db.ExecuteAsync(
                """
                UPDATE clientes SET nombre = @nombre, documento = @documento, telefono = @telefono, email = @email,
                       direccion = @direccion, limite_credito = @limite
                WHERE id = @id
                """,
                args);
        }
    }

    public Task<int> EliminarAsync(long id) =>
        db.ExecuteAsync("DELETE FROM clientes WHERE id = @id", CategoriasRepositorio.Args(("@id", id)));

    private static Cliente Map(DbDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = r.GetString(1),
        Documento = r.IsDBNull(2) ? null : r.GetString(2),
        Telefono = r.IsDBNull(3) ? null : r.GetString(3),
        Email = r.IsDBNull(4) ? null : r.GetString(4),
        Direccion = r.IsDBNull(5) ? null : r.GetString(5),
        LimiteCredito = r.GetDecimal(6),
        FechaRegistro = r.GetDateTime(7),
    };
}

/// <summary>CRUD de productos (con JOIN a categoría y proveedor).</summary>
public sealed class ProductosRepositorio(Database db)
{
    public Task<List<Producto>> ListarAsync(string? filtro = null) =>
        db.QueryAsync(
            """
            SELECT p.id, p.codigo, p.nombre, p.categoria_id, p.proveedor_id, p.precio, p.existencia, p.activo,
                   c.nombre AS categoria, v.nombre AS proveedor
            FROM productos p
            INNER JOIN categorias c ON c.id = p.categoria_id
            LEFT JOIN proveedores v ON v.id = p.proveedor_id
            WHERE @f IS NULL OR p.nombre LIKE @f COLLATE ES_CI_AI OR p.codigo LIKE @f COLLATE ES_CI_AI OR c.nombre LIKE @f COLLATE ES_CI_AI
            ORDER BY p.nombre
            """,
            Map,
            CategoriasRepositorio.Args(("@f", CategoriasRepositorio.Like(filtro))));

    public async Task GuardarAsync(Producto p)
    {
        var args = CategoriasRepositorio.Args(
            ("@id", p.Id),
            ("@codigo", p.Codigo.Trim().ToUpperInvariant()),
            ("@nombre", p.Nombre.Trim()),
            ("@categoria", p.CategoriaId),
            ("@proveedor", p.ProveedorId),
            ("@precio", p.Precio),
            ("@existencia", p.Existencia),
            ("@activo", p.Activo));
        if (p.Id == 0)
        {
            p.Id = Convert.ToInt64(await db.ScalarAsync(
                """
                INSERT INTO productos (codigo, nombre, categoria_id, proveedor_id, precio, existencia, activo)
                VALUES (@codigo, @nombre, @categoria, @proveedor, @precio, @existencia, @activo) RETURNING id
                """,
                args));
        }
        else
        {
            await db.ExecuteAsync(
                """
                UPDATE productos SET codigo = @codigo, nombre = @nombre, categoria_id = @categoria, proveedor_id = @proveedor,
                       precio = @precio, existencia = @existencia, activo = @activo
                WHERE id = @id
                """,
                args);
        }
    }

    public Task<int> EliminarAsync(long id) =>
        db.ExecuteAsync("DELETE FROM productos WHERE id = @id", CategoriasRepositorio.Args(("@id", id)));

    private static Producto Map(DbDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Codigo = r.GetString(1),
        Nombre = r.GetString(2),
        CategoriaId = r.GetInt64(3),
        ProveedorId = r.IsDBNull(4) ? null : r.GetInt64(4),
        Precio = r.GetDecimal(5),
        Existencia = r.GetInt64(6),
        Activo = r.GetBoolean(7),
        CategoriaNombre = r.GetString(8),
        ProveedorNombre = r.IsDBNull(9) ? null : r.GetString(9),
    };
}

/// <summary>Totales para la pantalla de inicio.</summary>
public sealed class ResumenRepositorio(Database db)
{
    public async Task<(long Categorias, long Productos, long Clientes, long Proveedores)> ContarAsync()
    {
        var fila = await db.QueryAsync(
            """
            SELECT (SELECT COUNT(*) FROM categorias), (SELECT COUNT(*) FROM productos),
                   (SELECT COUNT(*) FROM clientes), (SELECT COUNT(*) FROM proveedores)
            """,
            r => (r.GetInt64(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3)));
        return fila[0];
    }
}
