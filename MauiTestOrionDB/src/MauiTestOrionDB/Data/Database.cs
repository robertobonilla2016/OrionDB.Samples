using System.Data.Common;
using OrionDB.Data;

namespace MauiTestOrionDB.Data;

/// <summary>
/// Acceso a la base OrionDB de la app. Cada operación abre su propia conexión: OrionDB comparte
/// una sola instancia del motor por archivo dentro del proceso, así que abrir y cerrar es barato.
/// </summary>
public sealed class Database
{
    private readonly string _connectionString;
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private bool _initialized;

    public Database(string path)
    {
        Path = path;
        _connectionString = new OrionDbConnectionStringBuilder
        {
            DataSource = path,
            Mode = OrionDbOpenMode.ReadWriteCreate,
        }.ConnectionString;
    }

    /// <summary>Ruta del archivo .oriondb.</summary>
    public string Path { get; }

    /// <summary>Abre una conexión (crea el esquema y los datos de ejemplo la primera vez).</summary>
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

    /// <summary>Crea las tablas si no existen y carga datos de ejemplo en una base nueva.</summary>
    public async Task EnsureCreatedAsync(CancellationToken ct = default)
    {
        if (_initialized)
        {
            return;
        }

        await _initGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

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

    /// <summary>Ejecuta una consulta y convierte cada fila con <paramref name="map"/>.</summary>
    public async Task<List<T>> QueryAsync<T>(string sql, Func<DbDataReader, T> map, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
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

    /// <summary>Ejecuta INSERT/UPDATE/DELETE y devuelve las filas afectadas.</summary>
    public async Task<int> ExecuteAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct).ConfigureAwait(false);
        await using var command = CreateCommand(connection, null, sql, parameters);
        return await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Ejecuta una sentencia que devuelve un solo valor (por ejemplo INSERT ... RETURNING id).</summary>
    public async Task<object?> ScalarAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct).ConfigureAwait(false);
        await using var command = CreateCommand(connection, null, sql, parameters);
        var value = await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return value is DBNull ? null : value;
    }

    private static async Task ExecuteAsync(OrionDbConnection connection, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var command = CreateCommand(connection, tx, sql, null);
        await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private static async Task<object?> ScalarAsync(OrionDbConnection connection, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var command = CreateCommand(connection, tx, sql, null);
        return await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
    }

    private static OrionDbCommand CreateCommand(OrionDbConnection connection, DbTransaction? tx, string sql, IReadOnlyDictionary<string, object?>? parameters)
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
}
