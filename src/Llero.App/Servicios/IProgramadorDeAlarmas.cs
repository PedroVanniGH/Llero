namespace Llero.App.Servicios;

/// <summary>
/// Programa las alarmas en el sistema operativo. La implementación es de Android
/// (<c>Platforms/Android/Alarmas/ProgramadorDeAlarmasAndroid</c>): suenan aunque la App esté cerrada
/// y sin internet, porque las dispara el propio teléfono.
/// </summary>
public interface IProgramadorDeAlarmas
{
    /// <summary>Cancela las alarmas programadas antes y programa estas.</summary>
    void Programar(IReadOnlyList<AlarmaLocal> alarmas);

    /// <summary>Cancela todas las alarmas y las notificaciones que estén sonando.</summary>
    void CancelarTodas();
}
