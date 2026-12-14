using MauiTestOrionDB.Data;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _auth = ServiceLocator.Get<AuthService>();

    public LoginPage()
    {
        InitializeComponent();
        UsuarioEntry.Completed += (_, _) => ClaveEntry.Focus();
    }

    private async void OnIngresar(object? sender, EventArgs e)
    {
        if (!_auth.Ingresar(UsuarioEntry.Text, ClaveEntry.Text))
        {
            ErrorLabel.Text = "Usuario o contraseña incorrectos.";
            ErrorLabel.IsVisible = true;
            ClaveEntry.Text = string.Empty;
            return;
        }

        ErrorLabel.IsVisible = false;

        // Crea la base y el esquema (la primera vez) antes de entrar al menú.
        var ok = await Ui.IntentarAsync(this, () => ServiceLocator.Get<Database>().EnsureCreatedAsync());
        if (ok)
        {
            App.MostrarMenu();
        }
    }
}
