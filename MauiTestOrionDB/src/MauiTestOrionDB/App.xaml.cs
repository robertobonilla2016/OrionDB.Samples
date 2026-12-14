using MauiTestOrionDB.Pages;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState) =>
		new(new NavigationPage(new LoginPage())) { Title = "Maui Test OrionDB" };

	/// <summary>Tras un login correcto: muestra el menú principal (Shell con los 4 CRUD).</summary>
	public static void MostrarMenu() => CambiarPagina(new AppShell());

	/// <summary>Cierra la sesión y vuelve al login.</summary>
	public static void CerrarSesion()
	{
		ServiceLocator.Get<AuthService>().Salir();
		CambiarPagina(new NavigationPage(new LoginPage()));
	}

	private static void CambiarPagina(Page page)
	{
		var window = Current?.Windows.FirstOrDefault();
		if (window is not null)
		{
			window.Page = page;
		}
	}
}
