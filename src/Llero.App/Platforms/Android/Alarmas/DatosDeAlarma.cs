using Android.App;
using Android.Content;
using Llero.App.Servicios;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Guarda una <see cref="AlarmaLocal"/> en un Intent y la vuelve a leer. Android le entrega ese Intent al
/// receptor cuando llega la hora, aunque la App esté cerrada: no se puede pasar el objeto, solo datos simples.
/// </summary>
public static class DatosDeAlarma
{
    private const string Hora = "llero.hora";
    private const string Sonido = "llero.sonido";
    private const string Tomas = "llero.tomas";
    private const string Titulo = "llero.titulo";
    private const string Texto = "llero.texto";
    private const string PuedePosponer = "llero.posponer";
    private const string MinutosQueSuena = "llero.minutos";

    /// <summary>Nombre del estado elegido en un botón de la notificación (Tomada, NoTomada o Pospuesta).</summary>
    public const string Estado = "llero.estado";

    /// <summary>Id de la notificación a cerrar al tocar un botón.</summary>
    public const string Notificacion = "llero.notificacion";

    /// <summary>
    /// Agrega Immutable (nadie fuera de la App puede cambiar el Intent) cuando el Android lo tiene (6.0 o más).
    /// Desde Android 12 es obligatorio; en versiones viejas no existe.
    /// </summary>
    public static PendingIntentFlags Banderas(PendingIntentFlags banderas)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
            return banderas | PendingIntentFlags.Immutable;

        return banderas;
    }

    public static void Escribir(Intent intent, AlarmaLocal alarma)
    {
        intent.PutExtra(Hora, alarma.HoraUtc.Ticks);
        intent.PutExtra(Sonido, alarma.NumeroDeSonido);
        EscribirTomas(intent, alarma.TomaIds);
        intent.PutExtra(Titulo, alarma.Titulo);
        intent.PutExtra(Texto, alarma.Texto);
        intent.PutExtra(PuedePosponer, alarma.PuedePosponer);
        intent.PutExtra(MinutosQueSuena, alarma.MinutosQueSuena);
    }

    /// <summary>La alarma guardada en el Intent, o null si le faltan datos.</summary>
    public static AlarmaLocal? Leer(Intent intent)
    {
        var tomas = LeerTomas(intent);
        if (tomas.Count == 0)
            return null;

        return new AlarmaLocal(
            new DateTime(intent.GetLongExtra(Hora, 0), DateTimeKind.Utc),
            intent.GetIntExtra(Sonido, 1),
            tomas,
            intent.GetStringExtra(Titulo) ?? "Es hora de tu medicación",
            intent.GetStringExtra(Texto) ?? string.Empty,
            intent.GetBooleanExtra(PuedePosponer, false),
            intent.GetIntExtra(MinutosQueSuena, 1));
    }

    public static void EscribirTomas(Intent intent, IReadOnlyList<Guid> tomaIds)
    {
        intent.PutExtra(Tomas, tomaIds.Select(id => id.ToString()).ToArray());
    }

    /// <summary>Saca las tomas del Intent, para que no se atiendan dos veces si Android vuelve a entregarlo.</summary>
    public static void BorrarTomas(Intent intent)
    {
        intent.RemoveExtra(Tomas);
    }

    /// <summary>Los Ids de las tomas; los que no se pueden leer se ignoran.</summary>
    public static IReadOnlyList<Guid> LeerTomas(Intent intent)
    {
        var textos = intent.GetStringArrayExtra(Tomas) ?? [];
        return textos
            .Select(texto => Guid.TryParse(texto, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .ToList();
    }
}
