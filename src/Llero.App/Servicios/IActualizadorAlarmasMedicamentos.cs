namespace Llero.App.Servicios;

/// <summary>Retira del teléfono las tomas y alarmas del medicamento dado de baja en la API.</summary>
public interface IActualizadorAlarmasMedicamentos
{
    Task RetirarMedicamentoAsync(Guid perfilId, Guid medicamentoId);
    Task ActualizarTratamientoAsync(Guid perfilId);
}
