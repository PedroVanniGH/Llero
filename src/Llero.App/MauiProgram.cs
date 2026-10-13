using Llero.App.Servicios;
using Llero.App.Vistas;
using Llero.App.VistasModelo;
using Microsoft.Extensions.Logging;

namespace Llero.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Inyección de dependencias. Singleton: una sola instancia en toda la app (la sesión se comparte).
		// Transient: una instancia nueva cada vez que se abre la pantalla.
		builder.Services.AddSingleton(new HttpClient
		{
			BaseAddress = new Uri(ConfiguracionApi.UrlBase),
			Timeout = TimeSpan.FromSeconds(20)
		});
		builder.Services.AddSingleton<IServicioAutenticacion, ServicioAutenticacion>();

		// Pendiente (Tema 1, Issue #7): reemplazar por el servicio que llama a la API.
		builder.Services.AddSingleton<IServicioPastillero, ServicioPastilleroEjemplo>();

		builder.Services.AddSingleton<AppShell>();
		builder.Services.AddTransient<IngresarPagina>();
		builder.Services.AddTransient<IngresarVistaModelo>();
		builder.Services.AddTransient<RegistrarPagina>();
		builder.Services.AddTransient<RegistrarVistaModelo>();
		builder.Services.AddTransient<PastilleroPrincipalPagina>();
		builder.Services.AddTransient<PastilleroPrincipalVistaModelo>();

#if ANDROID
		// Android dibuja una línea debajo de cada Entry; acá el campo ya va dentro de una caja con borde (estilo CajaCampo).
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SinSubrayado", (handler, _) =>
			handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent));
#endif

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
