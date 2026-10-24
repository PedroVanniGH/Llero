using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Estructura y contenido recibidos de la API, conservando sus identificadores reales.</summary>
public record PastilleroInfo(
    Guid Id, Guid PerfilId, string Nombre, DisenoPastillero Diseno, ModalidadPastillero Modalidad,
    IReadOnlyList<MomentoInfo> Momentos, IReadOnlyList<CasilleroInfo> Casilleros,
    DistribucionPastilleroInfo? Distribucion = null);
