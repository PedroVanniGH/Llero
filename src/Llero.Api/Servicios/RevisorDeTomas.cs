using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Servicios;

/// <summary>
/// Lo que hace /revisar-tomas cada 5 minutos: genera las tomas de los próximos días de todos los perfiles
/// y marca "Sin confirmar" las que vencieron sin respuesta. Es idempotente: si se llama dos veces seguidas,
/// la segunda no encuentra nada que generar ni que marcar.
/// </summary>
public class RevisorDeTomas
{
    /// <summary>Días que se generan por adelantado: hoy y los dos siguientes (los que descarga la App).</summary>
    public const int DiasAGenerar = 3;

    private readonly ContextoAplicacion _contexto;
    private readonly GeneradorDeTomas _generador;
    private readonly ReacomodadorDeTomas _reacomodador;

    public RevisorDeTomas(ContextoAplicacion contexto, GeneradorDeTomas generador, ReacomodadorDeTomas reacomodador)
    {
        _contexto = contexto;
        _generador = generador;
        _reacomodador = reacomodador;
    }

    /// <param name="ahora">Momento de la revisión, en UTC.</param>
    public async Task<ResultadoRevisionDto> RevisarAsync(DateTime ahora)
    {
        int generadas = await GenerarProximosDiasAsync(ahora);

        // Candidatas: esperan respuesta y ya sonaron. Si vencieron o no lo decide la configuración de cada titular.
        var candidatas = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => !t.Medicamento.EstaDeBaja
                && (t.Estado == EstadoToma.Pendiente || t.Estado == EstadoToma.Pospuesta) && t.FechaHoraProgramada <= ahora)
            .OrderBy(t => t.FechaHoraProgramada)
            .ToListAsync();

        var configuraciones = await ConfiguracionesPorPerfilAsync(candidatas);
        int marcadas = 0;
        int reprogramadas = 0;

        foreach (var toma in candidatas)
        {
            // Una toma reacomodada en esta misma pasada puede haber quedado en el futuro: VencimientoDe usa su hora nueva.
            var vencimiento = configuraciones[toma.Medicamento.PerfilId].VencimientoDe(toma);
            if (vencimiento is null || vencimiento > ahora)
                continue;

            toma.MarcarSinConfirmar();
            marcadas++;

            reprogramadas += (await _reacomodador.ReacomodarJornadasSiguientesAsync(toma)).Count;
        }

        await _contexto.SaveChangesAsync();

        return new ResultadoRevisionDto(generadas, marcadas, reprogramadas);
    }

    // Genera hoy y los próximos días de cada perfil que tiene pastillero.
    private async Task<int> GenerarProximosDiasAsync(DateTime ahora)
    {
        var hoy = HoraArgentina.Hoy(ahora);
        var perfilIds = await _contexto.Pastilleros.Select(p => p.PerfilId).Distinct().ToListAsync();

        int generadas = 0;
        foreach (var perfilId in perfilIds)
        {
            generadas += await _generador.GenerarAsync(perfilId, hoy, hoy.AddDays(DiasAGenerar - 1));
        }

        return generadas;
    }

    // La configuración de alarmas que vale para cada perfil es la de su titular (para un perfil a cargo,
    // la de quien lo administra). Si el titular nunca la cambió, se usan los valores de la especificación.
    private async Task<Dictionary<Guid, ConfiguracionAlarma>> ConfiguracionesPorPerfilAsync(List<Toma> tomas)
    {
        var perfilIds = tomas.Select(t => t.Medicamento.PerfilId).Distinct().ToList();

        var titulares = await _contexto.Perfiles
            .Where(p => perfilIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.TitularUsuarioId);

        var usuarioIds = titulares.Values.Distinct().ToList();
        var guardadas = await _contexto.ConfiguracionesAlarma
            .Where(c => usuarioIds.Contains(c.UsuarioId))
            .ToDictionaryAsync(c => c.UsuarioId);

        // GetValueOrDefault devuelve null si el titular no tiene configuración guardada; ?? pone la de fábrica.
        return titulares.ToDictionary(
            par => par.Key,
            par => guardadas.GetValueOrDefault(par.Value) ?? new ConfiguracionAlarma(par.Value));
    }
}
