using System.Globalization;
using OrionDB.Data;

namespace MauiTestOrionDB.Services;

/// <summary>Ayudas comunes de la interfaz.</summary>
public static class Ui
{
    /// <summary>Ejecuta una operación y muestra los errores de OrionDB (FK, UNIQUE, CHECK...) en un mensaje.</summary>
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

    public static Task AvisoAsync(Page page, string mensaje) => page.DisplayAlertAsync("Validación", mensaje, "Aceptar");

    public static Task<bool> ConfirmarAsync(Page page, string mensaje) =>
        page.DisplayAlertAsync("Confirmar", mensaje, "Eliminar", "Cancelar");

    /// <summary>Acepta "1.5" y "1,5".</summary>
    public static bool TryDecimal(string? texto, out decimal valor) =>
        decimal.TryParse((texto ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out valor);

    public static string Texto(decimal valor) => valor.ToString("0.00", CultureInfo.InvariantCulture);
}
