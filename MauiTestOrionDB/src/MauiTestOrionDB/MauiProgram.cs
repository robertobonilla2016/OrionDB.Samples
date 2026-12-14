using MauiTestOrionDB.Data;
using MauiTestOrionDB.Services;
using Microsoft.Extensions.Logging;

namespace MauiTestOrionDB;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		// La app está en español: los mensajes de OrionDB (llaves foráneas, duplicados...) también,
		// aunque el teléfono esté en otro idioma. OrionDB elige el idioma por CurrentUICulture.
		var espanol = new System.Globalization.CultureInfo("es-SV");
		System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = espanol;
		System.Globalization.CultureInfo.CurrentUICulture = espanol;

		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Base OrionDB en la carpeta privada de la app (en Android: /data/data/<paquete>/files).
		builder.Services.AddSingleton(_ => new Database(Path.Combine(FileSystem.AppDataDirectory, "tienda.oriondb")));
		builder.Services.AddSingleton<CategoriasRepositorio>();
		builder.Services.AddSingleton<ProveedoresRepositorio>();
		builder.Services.AddSingleton<ClientesRepositorio>();
		builder.Services.AddSingleton<ProductosRepositorio>();
		builder.Services.AddSingleton<ResumenRepositorio>();
		builder.Services.AddSingleton<AuthService>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();
		ServiceLocator.Provider = app.Services;
		return app;
	}
}
