using Android.App;
using Android.Content;
using AndroidX.Core.App;
using Llero.App.Servicios;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Programa las alarmas con AlarmManager, el servicio de Android que despierta al teléfono a una hora exacta
/// y le avisa a <see cref="ReceptorDeAlarma"/>, aunque la App esté cerrada. Usa SetAlarmClock (el mismo mecanismo
/// que el reloj despertador): es exacta y Android no la demora para ahorrar batería.
/// </summary>
public class ProgramadorDeAlarmasAndroid : IProgramadorDeAlarmas
{
    // Cuántas alarmas quedaron programadas, para poder cancelarlas la próxima vez (cada una tiene un número 0..n-1).
    private const string ClaveCantidad = "alarmas-programadas";

    public void Programar(IReadOnlyList<AlarmaLocal> alarmas)
    {
        var contexto = global::Android.App.Application.Context;
        var administrador = ObtenerAdministrador(contexto);

        Cancelar(contexto, administrador);

        for (int numero = 0; numero < alarmas.Count; numero++)
        {
            var alarma = alarmas[numero];
            var intent = new Intent(contexto, typeof(ReceptorDeAlarma));
            DatosDeAlarma.Escribir(intent, alarma);

            // UpdateCurrent: si ya existía con ese número, se reemplazan los datos.
            var aviso = PendingIntent.GetBroadcast(contexto, numero, intent, DatosDeAlarma.Banderas(PendingIntentFlags.UpdateCurrent))!;
            long milisegundos = new DateTimeOffset(DateTime.SpecifyKind(alarma.HoraUtc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

            if (PuedeUsarAlarmasExactas(administrador))
            {
                var info = new AlarmManager.AlarmClockInfo(milisegundos, AbrirApp(contexto, numero, alarma.TomaIds));
                administrador.SetAlarmClock(info, aviso);
            }
            else if (OperatingSystem.IsAndroidVersionAtLeast(23))
            {
                // Sin permiso de alarmas exactas: suena igual, pero Android puede atrasarla unos minutos.
                administrador.SetAndAllowWhileIdle(AlarmType.RtcWakeup, milisegundos, aviso);
            }
            else
            {
                administrador.Set(AlarmType.RtcWakeup, milisegundos, aviso);
            }
        }

        Preferences.Default.Set(ClaveCantidad, alarmas.Count);
    }

    public void CancelarTodas()
    {
        var contexto = global::Android.App.Application.Context;
        Cancelar(contexto, ObtenerAdministrador(contexto));
        Preferences.Default.Set(ClaveCantidad, 0);

        NotificationManagerCompat.From(contexto)!.CancelAll();
    }

    public void CerrarAviso(IReadOnlyList<Guid> tomaIds)
    {
        if (tomaIds.Count > 0)
            NotificacionDeAlarma.Cerrar(global::Android.App.Application.Context, NotificacionDeAlarma.IdDeNotificacion(tomaIds));
    }

    /// <summary>
    /// En Android 12 o más, las alarmas exactas necesitan permiso (en 13 o más lo da USE_EXACT_ALARM del manifiesto).
    /// </summary>
    public static bool PuedeUsarAlarmasExactas(AlarmManager administrador)
    {
        return !OperatingSystem.IsAndroidVersionAtLeast(31) || administrador.CanScheduleExactAlarms();
    }

    public static AlarmManager ObtenerAdministrador(Context contexto)
    {
        return (AlarmManager)contexto.GetSystemService(Context.AlarmService)!;
    }

    // Un PendingIntent se identifica por su número y su receptor (no por los datos): con eso alcanza para encontrarlo.
    private static void Cancelar(Context contexto, AlarmManager administrador)
    {
        int cantidad = Preferences.Default.Get(ClaveCantidad, 0);

        for (int numero = 0; numero < cantidad; numero++)
        {
            var intent = new Intent(contexto, typeof(ReceptorDeAlarma));
            var aviso = PendingIntent.GetBroadcast(contexto, numero, intent, DatosDeAlarma.Banderas(PendingIntentFlags.NoCreate));
            if (aviso is null)
                continue;

            administrador.Cancel(aviso);
            aviso.Cancel();
        }
    }

    // Lo que se abre al tocar el ícono de alarma de la barra de estado: la App en la pantalla de esa alarma.
    private static PendingIntent AbrirApp(Context contexto, int numero, IReadOnlyList<Guid> tomaIds)
    {
        var intent = new Intent(contexto, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
        DatosDeAlarma.EscribirTomas(intent, tomaIds);
        return PendingIntent.GetActivity(contexto, numero, intent, DatosDeAlarma.Banderas(PendingIntentFlags.UpdateCurrent))!;
    }
}
