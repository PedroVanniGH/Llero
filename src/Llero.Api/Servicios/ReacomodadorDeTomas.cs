using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Servicios;

/// <summary>
/// Opción (a) del diseño §4: cuando la última toma de una jornada cada X horas recibe una respuesta
/// (del usuario o del cron, que la marca Sin confirmar), atrasa las tomas ya guardadas de las jornadas
/// siguientes para que ninguna se tome antes de tiempo. La cuenta la hace el dominio
/// (<see cref="HorarioCadaXHoras.Reacomodar"/>); acá solo se cargan las tomas.
/// </summary>
public class ReacomodadorDeTomas
{
    private readonly ContextoAplicacion _contexto;

    public ReacomodadorDeTomas(ContextoAplicacion contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Reacomoda las jornadas siguientes si corresponde. No guarda: quien lo llama hace un solo SaveChanges
    /// con la respuesta y las horas nuevas, así se guarda todo junto o nada.
    /// </summary>
    /// <param name="toma">La toma que se acaba de responder, con su medicamento cargado.</param>
    /// <returns>Las tomas que cambiaron de hora (vacía si no era la última de la jornada o sigue sin respuesta).</returns>
    public async Task<IReadOnlyList<Toma>> ReacomodarJornadasSiguientesAsync(Toma toma)
    {
        // Pendiente o Pospuesta todavía no tienen respuesta definitiva: se reacomoda cuando la tengan.
        if (!toma.EsUltimaDeLaJornada || toma.Estado is EstadoToma.Pendiente or EstadoToma.Pospuesta)
            return Array.Empty<Toma>();

        var siguientes = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => t.MedicamentoId == toma.MedicamentoId && t.Jornada > toma.Jornada)
            .ToListAsync();

        return HorarioCadaXHoras.Reacomodar(toma, siguientes);
    }
}
