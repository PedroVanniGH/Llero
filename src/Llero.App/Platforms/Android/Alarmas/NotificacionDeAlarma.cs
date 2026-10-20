using Android.App;
using Android.Content;
using Android.Media;
using AndroidX.Core.App;
using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Muestra la alarma como una notificación que suena con el tono de alarma, se repite mientras dura
/// (bandera Insistent), se ve aunque el teléfono esté bloqueado (pantalla completa) y se calla sola
/// cuando pasan los minutos configurados. Trae los botones para responder sin abrir la App.
/// </summary>
public static class NotificacionDeAlarma
{
    private const string IdDelCanal = "alarmas-tomas";

    public static void Mostrar(Context contexto, AlarmaLocal alarma)
    {
        CrearCanal(contexto);

        int id = IdDeNotificacion(alarma.TomaIds);
        bool varias = alarma.TomaIds.Count > 1;
        var abrir = AbrirApp(contexto, id, alarma.TomaIds);

        // Los métodos del Builder de Android devuelven el mismo Builder; se llaman uno por línea
        // (en vez de encadenarlos) porque el enlace con C# los marca como posiblemente null.
        var constructor = new NotificationCompat.Builder(contexto, IdDelCanal);
        constructor.SetSmallIcon(Resource.Mipmap.appicon);
        constructor.SetContentTitle(alarma.Titulo);
        constructor.SetContentText(alarma.Texto);
        constructor.SetStyle(new NotificationCompat.BigTextStyle().BigText(alarma.Texto));
        constructor.SetPriority(NotificationCompat.PriorityMax);
        constructor.SetCategory(NotificationCompat.CategoryAlarm);
        constructor.SetContentIntent(abrir);
        constructor.SetFullScreenIntent(abrir, true);
        constructor.SetOngoing(true);
        constructor.SetAutoCancel(false);
        constructor.SetTimeoutAfter(alarma.MinutosQueSuena * 60_000L);
        constructor.AddAction(0, varias ? "Tomé todas" : "La tomé", Boton(contexto, alarma, EstadoToma.Tomada, id, 0));
        constructor.AddAction(0, varias ? "No las tomé" : "No la tomé", Boton(contexto, alarma, EstadoToma.NoTomada, id, 1));

        if (alarma.PuedePosponer)
            constructor.AddAction(0, "Ahora la tomo", Boton(contexto, alarma, EstadoToma.Pospuesta, id, 2));

        var notificacion = constructor.Build()!;
        // Insistent: el sonido se repite hasta que se responde o se cumple el tiempo.
        notificacion.Flags |= NotificationFlags.Insistent;

        try
        {
            NotificationManagerCompat.From(contexto)!.Notify(id, notificacion);
        }
        catch (Java.Lang.SecurityException)
        {
            // El usuario no dio permiso de notificaciones (Android 13 o más): no hay forma de mostrarla.
        }
    }

    /// <summary>Cierra la notificación de esa alarma.</summary>
    public static void Cerrar(Context contexto, int id)
    {
        NotificationManagerCompat.From(contexto)!.Cancel(id);
    }

    /// <summary>
    /// El mismo grupo de tomas siempre da el mismo número, así el segundo sonido reemplaza al primero
    /// en vez de mostrar dos notificaciones. Sale de los bytes del Id más chico del grupo.
    /// </summary>
    public static int IdDeNotificacion(IReadOnlyList<Guid> tomaIds)
    {
        return BitConverter.ToInt32(tomaIds.Min().ToByteArray(), 0);
    }

    // El canal (Android 8 o más) define el sonido y la importancia. Crearlo de nuevo no hace nada si ya existe.
    private static void CrearCanal(Context contexto)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        var canal = new NotificationChannel(IdDelCanal, "Alarmas de medicamentos", NotificationImportance.High)
        {
            Description = "Avisa cuándo tomar cada medicamento."
        };

        var audio = new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Alarm)!
            .SetContentType(AudioContentType.Sonification)!
            .Build();
        canal.SetSound(RingtoneManager.GetDefaultUri(RingtoneType.Alarm), audio);
        canal.EnableVibration(true);

        var administrador = (NotificationManager)contexto.GetSystemService(Context.NotificationService)!;
        administrador.CreateNotificationChannel(canal);
    }

    // Abre la App en la pantalla de alarma: MainActivity lee las tomas del Intent.
    private static PendingIntent AbrirApp(Context contexto, int id, IReadOnlyList<Guid> tomaIds)
    {
        var intent = new Intent(contexto, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
        DatosDeAlarma.EscribirTomas(intent, tomaIds);
        return PendingIntent.GetActivity(contexto, id, intent, DatosDeAlarma.Banderas(PendingIntentFlags.UpdateCurrent))!;
    }

    // Cada botón manda a ReceptorDeRespuestaAlarma el estado elegido y las tomas de la alarma.
    private static PendingIntent Boton(Context contexto, AlarmaLocal alarma, EstadoToma estado, int idNotificacion, int numeroDeBoton)
    {
        var intent = new Intent(contexto, typeof(ReceptorDeRespuestaAlarma));
        DatosDeAlarma.EscribirTomas(intent, alarma.TomaIds);
        intent.PutExtra(DatosDeAlarma.Estado, estado.ToString());
        intent.PutExtra(DatosDeAlarma.Notificacion, idNotificacion);

        // unchecked: si la cuenta se pasa del máximo de int, da la vuelta en vez de fallar. Solo importa que
        // cada botón tenga un número distinto, porque si no, Android reutiliza el mismo PendingIntent.
        int numero = unchecked(idNotificacion * 3 + numeroDeBoton);
        return PendingIntent.GetBroadcast(contexto, numero, intent, DatosDeAlarma.Banderas(PendingIntentFlags.UpdateCurrent))!;
    }
}
