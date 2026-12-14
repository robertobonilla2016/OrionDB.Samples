namespace MauiTestOrionDB.Data;

/// <summary>Esquema SQL de la app y datos de ejemplo.</summary>
internal static class Schema
{
    public static readonly string[] Tables =
    [
        """
        CREATE TABLE IF NOT EXISTS categorias (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre      VARCHAR(80) NOT NULL COLLATE ES_CI_AI UNIQUE,
            descripcion TEXT
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS proveedores (
            id        INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre    VARCHAR(120) NOT NULL COLLATE ES_CI_AI UNIQUE,
            contacto  VARCHAR(120),
            telefono  VARCHAR(30),
            email     VARCHAR(120),
            activo    BOOLEAN NOT NULL DEFAULT TRUE
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS clientes (
            id              INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre          VARCHAR(120) NOT NULL COLLATE ES_CI_AI,
            documento       VARCHAR(20) UNIQUE,
            telefono        VARCHAR(30),
            email           VARCHAR(120),
            direccion       TEXT,
            limite_credito  DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (limite_credito >= 0),
            fecha_registro  DATETIME NOT NULL
        )
        """,
        """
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
        """,
        "CREATE INDEX IF NOT EXISTS ix_productos_categoria ON productos (categoria_id)",
        "CREATE INDEX IF NOT EXISTS ix_productos_proveedor ON productos (proveedor_id)",
    ];

    public static readonly string[] SeedData =
    [
        """
        INSERT INTO categorias (nombre, descripcion) VALUES
            ('Bebidas', 'Gaseosas, jugos y agua'),
            ('Abarrotes', 'Granos básicos y enlatados'),
            ('Limpieza', 'Productos de limpieza del hogar')
        """,
        """
        INSERT INTO proveedores (nombre, contacto, telefono, email, activo) VALUES
            ('Distribuidora Central', 'Ana López', '2222-1000', 'ventas@central.example', TRUE),
            ('Importadora del Pacífico', 'Carlos Peña', '2250-3300', 'pedidos@pacifico.example', TRUE)
        """,
        """
        INSERT INTO clientes (nombre, documento, telefono, email, direccion, limite_credito, fecha_registro) VALUES
            ('José Álvarez', '01234567-8', '7000-1111', 'jose@example.com', 'San Salvador', 500.00, NOW()),
            ('María Muñoz', '09876543-2', '7000-2222', 'maria@example.com', 'Santa Ana', 1250.50, NOW())
        """,
        """
        INSERT INTO productos (codigo, nombre, categoria_id, proveedor_id, precio, existencia) VALUES
            ('BEB-001', 'Agua purificada 600 ml', 1, 1, 0.50, 120),
            ('BEB-002', 'Jugo de naranja 1 L', 1, 2, 1.75, 40),
            ('ABA-001', 'Frijol rojo 1 lb', 2, 1, 1.10, 200),
            ('LIM-001', 'Detergente 1 kg', 3, 2, 3.25, 35)
        """,
    ];
}
