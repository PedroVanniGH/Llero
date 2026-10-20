namespace Llero.App.Servicios;

/// <summary>Retira la agenda local del perfil cuando la API confirma que se borró su pastillero.</summary>
public interface IActualizadorAlarmasPastilleros
{
    Task RetirarPastilleroAsync(Guid perfilId);
    Task ActualizarTratamientoAsync(Guid perfilId);
}
