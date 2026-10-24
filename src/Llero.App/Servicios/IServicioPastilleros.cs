using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Contrato de pastilleros reales para la futura UI. Los errores de API se propagan mediante ClienteApi.
/// Es independiente de IServicioPastillero, que alimenta la pantalla actual con entidades de ejemplo.
/// </summary>
public interface IServicioPastilleros
{
    Task<IReadOnlyList<PastilleroInfo>> ListarAsync(Guid perfilId);
    Task<PastilleroInfo> ObtenerAsync(Guid perfilId, Guid pastilleroId);
    Task<PastilleroInfo> CrearAsync(Guid perfilId, DatosCreacionPastillero datos);
    Task BorrarAsync(Guid perfilId, Guid pastilleroId);
    Task<PastilleroInfo> CambiarDisenoAsync(Guid perfilId, Guid pastilleroId, DisenoPastillero diseno);
    Task<PastilleroInfo> PersonalizarDistribucionAsync(
        Guid perfilId, Guid pastilleroId, DatosDistribucionPersonalizada distribucion);
    Task<PastilleroInfo> UsarDistribucionGeneradaAsync(Guid perfilId, Guid pastilleroId);
    Task<PastilleroInfo> CambiarModalidadAsync(Guid perfilId, Guid pastilleroId, ModalidadPastillero modalidad);
    Task<PastilleroInfo> AgregarMomentoAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte, TimeOnly hora);
    Task<PastilleroInfo> CambiarHoraAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte, TimeOnly hora);
    Task<PastilleroInfo> QuitarMomentoAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte);
    Task<PastilleroInfo> AgregarMedicamentoAsync(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId);
    Task<PastilleroInfo> QuitarMedicamentoAsync(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId);
}
