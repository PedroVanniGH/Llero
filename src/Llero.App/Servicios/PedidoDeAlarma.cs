namespace Llero.App.Servicios;

/// <summary>
/// Lleva las tomas de una alarma desde la notificación (MainActivity, código de Android) hasta la pantalla
/// de alarma (AppShell, código de MAUI). Si la App estaba cerrada, el pedido queda guardado hasta que el Shell
/// esté listo y haya sesión; si ya estaba abierta, el evento avisa enseguida.
/// </summary>
public class PedidoDeAlarma
{
    private IReadOnlyList<Guid>? _pendiente;

    /// <summary>Se dispara cuando llega un pedido nuevo (por ejemplo, al tocar la notificación con la App abierta).</summary>
    public event EventHandler? AlarmaPedida;

    /// <summary>Guarda las tomas a mostrar y avisa.</summary>
    public void Pedir(IReadOnlyList<Guid> tomaIds)
    {
        _pendiente = tomaIds;
        AlarmaPedida?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Devuelve el pedido pendiente y lo borra (así no se abre dos veces), o null si no hay.</summary>
    public IReadOnlyList<Guid>? Tomar()
    {
        var pedido = _pendiente;
        _pendiente = null;
        return pedido;
    }
}
