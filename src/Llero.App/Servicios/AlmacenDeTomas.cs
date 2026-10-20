using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Las tomas de los próximos días guardadas en el teléfono. Con ellas se programan las alarmas aunque no haya
/// internet, y se reprograman al reiniciar el celular (cuando todavía no hay red ni sesión cargada).
/// </summary>
public class AlmacenDeTomas
{
    private readonly ArchivoJson<List<TomaDelPerfil>> _archivo = new("tomas-descargadas.json");

    public async Task<IReadOnlyList<TomaDelPerfil>> LeerAsync()
    {
        return await _archivo.LeerAsync() ?? new List<TomaDelPerfil>();
    }

    /// <summary>
    /// Reemplaza lo guardado por lo que acaba de descargar, aplicando encima las respuestas que todavía están
    /// en la cola: la API no las conoce, y sin esto una toma ya respondida volvería a sonar.
    /// </summary>
    public async Task ReemplazarAsync(IEnumerable<TomaDelPerfil> descargadas, IEnumerable<RespuestaPendiente> pendientes)
    {
        await _archivo.GuardarAsync(Aplicar(descargadas, pendientes));
    }

    /// <summary>Registra en el teléfono respuestas que todavía no llegaron a la API.</summary>
    public async Task AplicarAsync(IEnumerable<RespuestaPendiente> respuestas)
    {
        await _archivo.GuardarAsync(Aplicar(await LeerAsync(), respuestas));
    }

    /// <summary>Borra todo (al cerrar sesión).</summary>
    public void Borrar()
    {
        _archivo.Borrar();
    }

    // Devuelve una lista nueva con cada toma modificada según su respuesta (si tiene).
    private static List<TomaDelPerfil> Aplicar(IEnumerable<TomaDelPerfil> tomas, IEnumerable<RespuestaPendiente> respuestas)
    {
        // Si hay varias respuestas para la misma toma, vale la última.
        var porToma = respuestas
            .GroupBy(r => r.TomaId)
            .ToDictionary(g => g.Key, g => g.Last());

        return tomas
            .Select(t => porToma.TryGetValue(t.Toma.Id, out var respuesta) ? t with { Toma = ConRespuesta(t, respuesta) } : t)
            .ToList();
    }

    // "with" crea una copia del record cambiando solo las propiedades indicadas: los records son inmutables.
    private static TomaInfo ConRespuesta(TomaDelPerfil guardada, RespuestaPendiente respuesta)
    {
        var toma = guardada.Toma;
        var momento = respuesta.Creada.UtcDateTime;

        // Si esta respuesta ya se aplicó (misma hora y mismo estado), no se aplica de nuevo: así una postergación
        // no se cuenta dos veces cuando las pendientes se vuelven a aplicar sobre lo guardado.
        if (toma.Estado == respuesta.Estado && toma.FechaHoraRespuesta == momento)
            return toma;

        return respuesta.Estado == EstadoToma.Pospuesta
            ? toma with { Estado = EstadoToma.Pospuesta, FechaHoraRespuesta = momento, VecesQueVolvioASonar = toma.VecesQueVolvioASonar + 1 }
            : toma with { Estado = respuesta.Estado, FechaHoraRespuesta = momento, FechaHoraReal = respuesta.HoraReal?.UtcDateTime };
    }
}
