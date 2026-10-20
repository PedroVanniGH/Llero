using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Servicios;

/// <summary>Dentro de la transacción del cambio: conserva historia y reconstruye solo agenda futura.</summary>
public class ActualizadorTratamientos(ContextoAplicacion contexto, GeneradorDeTomas generador)
{
    public async Task ActualizarAsync(Guid perfilId, DateTime ahora)
    {
        if (contexto.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Actualizar un tratamiento requiere una transacción.");
        var futuras = await contexto.Tomas.Where(t => t.Medicamento.PerfilId == perfilId
            && t.FechaHoraProgramada >= ahora && (t.Estado == EstadoToma.Pendiente || t.Estado == EstadoToma.Pospuesta))
            .ToListAsync();
        contexto.Tomas.RemoveRange(futuras);
        await contexto.SaveChangesAsync();
        var hoy = HoraArgentina.Hoy(ahora);
        await generador.GenerarAsync(perfilId, hoy, hoy.AddDays(2), noAntesDe: ahora);
    }
}
