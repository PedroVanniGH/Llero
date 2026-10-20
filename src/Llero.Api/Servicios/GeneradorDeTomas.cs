using Llero.Api.Datos;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Llero.Api.Servicios;

/// <summary>
/// Guarda en la base las tomas que faltan de un perfil para un rango de días. Qué tomas faltan lo decide
/// el dominio (<see cref="Llero.Dominio.Entidades.Pastillero.GenerarTomasFaltantes"/>); acá solo se cargan
/// los datos y se guarda. Llamarlo varias veces no duplica: solo inserta lo que no está.
/// </summary>
public class GeneradorDeTomas
{
    private readonly ContextoAplicacion _contexto;

    public GeneradorDeTomas(ContextoAplicacion contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Genera y guarda las tomas que faltan del perfil entre esas jornadas (incluidas).
    /// Si el perfil no tiene pastillero, no hace nada.
    /// </summary>
    /// <returns>Cuántas tomas nuevas se guardaron.</returns>
    public async Task<int> GenerarAsync(Guid perfilId, DateOnly desde, DateOnly hasta, DateTime? noAntesDe = null)
    {
        // El borrado del pastillero usa el mismo aislamiento para detectar generación concurrente.
        await using var transaccion = _contexto.Database.CurrentTransaction is null
            ? await _contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable) : null;
        var pastillero = await _contexto.Pastilleros
            .Include(p => p.Momentos)
            .Include(p => p.Casilleros).ThenInclude(c => c.Momento)
            .Include(p => p.Casilleros).ThenInclude(c => c.Medicamentos)
            .FirstOrDefaultAsync(p => p.PerfilId == perfilId);

        if (pastillero is null)
            return 0;

        var medicamentoIds = pastillero.Casilleros
            .SelectMany(c => c.Medicamentos)
            .Select(m => m.Id)
            .Distinct()
            .ToList();

        // Dos días antes del rango alcanzan: una jornada dura como mucho 24 h, así que una toma más vieja
        // más el intervalo nunca pasa la hora configurada de la primera jornada del rango.
        var desdeConMargen = desde.AddDays(-2);
        var existentes = await _contexto.Tomas
            .Where(t => medicamentoIds.Contains(t.MedicamentoId) && t.Jornada >= desdeConMargen && t.Jornada <= hasta)
            .ToListAsync();

        var nuevas = pastillero.GenerarTomasFaltantes(desde, hasta, existentes)
            .Where(t => noAntesDe is null || t.FechaHoraProgramada >= noAntesDe.Value).ToList();
        if (nuevas.Count == 0)
            return 0;

        _contexto.Tomas.AddRange(nuevas);

        try
        {
            await _contexto.SaveChangesAsync();
            if (transaccion is not null)
                await transaccion.CommitAsync();
        }
        catch (DbUpdateException error) when (transaccion is not null
            && error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Otro pedido (por ejemplo, el cron) las guardó al mismo tiempo. El índice único evitó el duplicado;
            // se descartan las nuestras y el próximo pedido completa lo que haya faltado.
            foreach (var toma in nuevas)
                _contexto.Entry(toma).State = EntityState.Detached;

            return 0;
        }

        return nuevas.Count;
    }
}
