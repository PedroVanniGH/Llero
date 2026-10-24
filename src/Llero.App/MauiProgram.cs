using Llero.App.Servicios;
using Llero.App.Servicios.Api;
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
				// Baloo 2 para títulos y Nunito para el resto, como en el diseño de Figma (licencia OFL).
				fonts.AddFont("Nunito-Regular.ttf", "Nunito");
				fonts.AddFont("Nunito-SemiBold.ttf", "NunitoSemiBold");
				fonts.AddFont("Nunito-Bold.ttf", "NunitoBold");
				fonts.AddFont("Nunito-ExtraBold.ttf", "NunitoExtraBold");
				fonts.AddFont("Baloo2-Bold.ttf", "Baloo2Bold");
				fonts.AddFont("Baloo2-ExtraBold.ttf", "Baloo2ExtraBold");
			});

		// Inyección de dependencias. Singleton: una sola instancia en toda la app (la sesión se comparte).
		// Transient: una instancia nueva cada vez que se abre la pantalla.
		builder.Services.AddSingleton(new HttpClient
		{
			BaseAddress = new Uri(ConfiguracionApi.UrlBase),
			Timeout = TimeSpan.FromSeconds(20)
		});
		builder.Services.AddSingleton<IServicioAutenticacion, ServicioAutenticacion>();

		// Singleton: AppShell se suscribe a su evento SesionVencida una sola vez, para toda la app.
		builder.Services.AddSingleton<ClienteApi>();
		builder.Services.AddSingleton<IServicioPerfiles, ServicioPerfiles>();
		builder.Services.AddSingleton<IServicioVinculos, ServicioVinculos>();
		builder.Services.AddSingleton<IServicioMedicamentos, ServicioMedicamentos>();
		builder.Services.AddSingleton<IServicioRecetas, ServicioRecetas>();
		builder.Services.AddSingleton<IServicioPastilleros, ServicioPastilleros>();
		builder.Services.AddSingleton<IServicioPlantillas, ServicioPlantillas>();

		// Tomas, historial y configuración de alarmas (Tema 3, Issue #9). Singleton: la cola de respuestas
		// y la suscripción al cambio de conexión tienen que ser una sola en toda la App.
		builder.Services.AddSingleton<ColaDeRespuestas>();
		builder.Services.AddSingleton<IServicioTomas, ServicioTomas>();
		builder.Services.AddSingleton<IExportadorHistorial, Platforms.Android.ExportadorHistorialPdf>();
		builder.Services.AddSingleton<IServicioHistorial, ServicioHistorial>();
		builder.Services.AddSingleton<IServicioConfiguracionAlarmas, ServicioConfiguracionAlarmas>();

		// Alarmas locales: suenan sin internet y sin servidor. Las implementaciones de Android están en Platforms/Android/Alarmas.
		builder.Services.AddSingleton<AlmacenDeTomas>();
		builder.Services.AddSingleton<IProgramadorDeAlarmas, Platforms.Android.Alarmas.ProgramadorDeAlarmasAndroid>();
		builder.Services.AddSingleton<IPermisosDeAlarmas, Platforms.Android.Alarmas.PermisosDeAlarmasAndroid>();
		builder.Services.AddSingleton<SincronizadorDeAlarmas>();
		builder.Services.AddSingleton<PedidoDeAlarma>();
		builder.Services.AddSingleton<IActualizadorAlarmasMedicamentos>(servicios =>
			servicios.GetRequiredService<SincronizadorDeAlarmas>());
		builder.Services.AddSingleton<IActualizadorAlarmasPastilleros>(servicios =>
			servicios.GetRequiredService<SincronizadorDeAlarmas>());

		// El perfil que se está mirando: lo comparten todas las pestañas, por eso es uno solo.
		builder.Services.AddSingleton<PerfilElegido>();

		builder.Services.AddSingleton<AppShell>();
		builder.Services.AddTransient<IngresarPagina>();
		builder.Services.AddTransient<IngresarVistaModelo>();
		builder.Services.AddTransient<RegistrarPagina>();
		builder.Services.AddTransient<RegistrarVistaModelo>();
		builder.Services.AddTransient<PastilleroPrincipalPagina>();
		builder.Services.AddTransient<PastilleroPrincipalVistaModelo>();
		builder.Services.AddTransient<AlarmaPagina>();
		builder.Services.AddTransient<AlarmaVistaModelo>();
		builder.Services.AddTransient<MedicamentosPagina>();
		builder.Services.AddTransient<MedicamentosVistaModelo>();
		builder.Services.AddTransient<MedicamentoPagina>();
		builder.Services.AddTransient<MedicamentoVistaModelo>();
		builder.Services.AddTransient<AsignarCasilleroPagina>();
		builder.Services.AddTransient<AsignarCasilleroVistaModelo>();
		builder.Services.AddTransient<ModeloPastilleroPagina>();
		builder.Services.AddTransient<ModeloPastilleroVistaModelo>();
		builder.Services.AddTransient<PastillerosPagina>();
		builder.Services.AddTransient<PastillerosVistaModelo>();
		builder.Services.AddTransient<HistorialPagina>();
		builder.Services.AddTransient<HistorialVistaModelo>();
		builder.Services.AddTransient<PerfilesVinculosPagina>();
		builder.Services.AddTransient<PerfilesVinculosVistaModelo>();
		builder.Services.AddTransient<PerfilACargoPagina>();
		builder.Services.AddTransient<PerfilACargoVistaModelo>();
		builder.Services.AddTransient<VincularmePagina>();
		builder.Services.AddTransient<VincularmeVistaModelo>();
		builder.Services.AddTransient<MiCuentaPagina>();
		builder.Services.AddTransient<MiCuentaVistaModelo>();
		builder.Services.AddTransient<RecetasPagina>();
		builder.Services.AddTransient<RecetasVistaModelo>();
		builder.Services.AddTransient<RecetaPagina>();
		builder.Services.AddTransient<RecetaVistaModelo>();
		builder.Services.AddTransient<NuevaRecetaPagina>();
		builder.Services.AddTransient<NuevaRecetaVistaModelo>();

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
