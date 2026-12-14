namespace MauiTestOrionDB;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
	}

	private async void OnCerrarSesion(object? sender, EventArgs e)
	{
		if (await DisplayAlertAsync("Cerrar sesión", "¿Deseas salir?", "Salir", "Cancelar"))
		{
			App.CerrarSesion();
		}
	}
}
