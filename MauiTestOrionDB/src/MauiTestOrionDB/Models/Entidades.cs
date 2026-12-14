namespace MauiTestOrionDB.Models;

/// <summary>Categoría de productos.</summary>
public sealed class Categoria
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public long TotalProductos { get; set; }

    public string Detalle => $"{TotalProductos} producto(s)" + (string.IsNullOrWhiteSpace(Descripcion) ? string.Empty : $" · {Descripcion}");

    public override string ToString() => Nombre;
}

/// <summary>Proveedor de productos.</summary>
public sealed class Proveedor
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Contacto { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public bool Activo { get; set; } = true;

    public string Detalle => string.Join(" · ", new[] { Contacto, Telefono, Email }.Where(s => !string.IsNullOrWhiteSpace(s)))
        + (Activo ? string.Empty : " (inactivo)");

    public override string ToString() => Nombre;
}

/// <summary>Cliente.</summary>
public sealed class Cliente
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Documento { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public decimal LimiteCredito { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public string Detalle => string.Join(" · ", new[] { Documento, Telefono, Email }.Where(s => !string.IsNullOrWhiteSpace(s)));

    public string Credito => $"Crédito: ${LimiteCredito:N2}";
}

/// <summary>Producto, con su categoría (obligatoria) y su proveedor (opcional).</summary>
public sealed class Producto
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public long CategoriaId { get; set; }
    public long? ProveedorId { get; set; }
    public decimal Precio { get; set; }
    public long Existencia { get; set; }
    public bool Activo { get; set; } = true;

    // Solo lectura: vienen del JOIN.
    public string? CategoriaNombre { get; set; }
    public string? ProveedorNombre { get; set; }

    public string Detalle => $"{Codigo} · {CategoriaNombre}" + (ProveedorNombre is null ? string.Empty : $" · {ProveedorNombre}");

    public string PrecioTexto => $"${Precio:N2}";

    public string ExistenciaTexto => $"Existencia: {Existencia}" + (Activo ? string.Empty : " (inactivo)");
}
