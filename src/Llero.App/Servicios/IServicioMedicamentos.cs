using Llero.App.Modelos;

namespace Llero.App.Servicios;

/// <summary>
/// Operaciones de medicamentos de un perfil. La API comprueba permisos y reglas del dominio.
/// Los errores se propagan como Api.ErrorDeApiException para mostrarlos en la pantalla.
/// </summary>
public interface IServicioMedicamentos
{
    Task<IReadOnlyList<MedicamentoInfo>> ListarAsync(Guid perfilId);
    Task<MedicamentoInfo> ObtenerAsync(Guid perfilId, Guid medicamentoId);
    Task<MedicamentoInfo> CrearAsync(Guid perfilId, DatosCreacionMedicamento datos);
    Task<MedicamentoInfo> ModificarAsync(Guid perfilId, Guid medicamentoId, DatosModificacionMedicamento datos);

    /// <summary>
    /// Suma las unidades indicadas y devuelve el medicamento con el stock guardado.
    /// Un conflicto de concurrencia devuelve ErrorDeApiException con Estado 409; no reintenta la carga.
    /// </summary>
    Task<MedicamentoInfo> CargarStockAsync(Guid perfilId, Guid medicamentoId, int cantidad);

    /// <summary>Da de baja en el servidor y después retira sus alarmas de este teléfono.</summary>
    Task BorrarAsync(Guid perfilId, Guid medicamentoId);
    Task<MedicamentoInfo> ModificarProgramacionAsync(Guid perfilId, Guid medicamentoId, DatosProgramacionMedicamento datos);
}
