namespace MauiTestOrionDB.Services;

/// <summary>Login fijo de prueba: usuario <c>admin</c>, contraseña <c>admin</c>.</summary>
public sealed class AuthService
{
    private const string Usuario = "admin";
    private const string Clave = "admin";

    public string? UsuarioActual { get; private set; }

    public bool Ingresar(string? usuario, string? clave)
    {
        var ok = string.Equals(usuario?.Trim(), Usuario, StringComparison.OrdinalIgnoreCase)
                 && string.Equals(clave, Clave, StringComparison.Ordinal);
        UsuarioActual = ok ? Usuario : null;
        return ok;
    }

    public void Salir() => UsuarioActual = null;
}

/// <summary>Acceso a los servicios registrados en <see cref="MauiProgram"/>.</summary>
public static class ServiceLocator
{
    public static IServiceProvider Provider { get; set; } = default!;

    public static T Get<T>() where T : notnull => Provider.GetRequiredService<T>();
}
