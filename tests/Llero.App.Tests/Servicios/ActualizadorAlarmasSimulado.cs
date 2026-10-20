using Llero.App.Servicios;

namespace Llero.App.Tests.Servicios;

public class ActualizadorAlarmasSimulado : IActualizadorAlarmasMedicamentos, IActualizadorAlarmasPastilleros
{
    public List<(Guid Perfil, Guid Medicamento)> Retirados { get; } = new();
    public List<Guid> PerfilesRetirados { get; } = new();
    public List<Guid> Actualizaciones { get; } = new();

    public Task ActualizarTratamientoAsync(Guid perfilId)
    {
        Actualizaciones.Add(perfilId);
        return Task.CompletedTask;
    }

    public Task RetirarPastilleroAsync(Guid perfilId)
    {
        PerfilesRetirados.Add(perfilId);
        return Task.CompletedTask;
    }

    public Task RetirarMedicamentoAsync(Guid perfilId, Guid medicamentoId)
    {
        Retirados.Add((perfilId, medicamentoId));
        return Task.CompletedTask;
    }
}
