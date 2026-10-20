namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Pedido para volver al horario configurado. La primera vez va sin confirmar: si el intervalo queda más corto,
/// la API responde 409 con el aviso y la App lo repite con Confirmado = true si el usuario acepta.
/// </summary>
public record VolverAlHorarioDto(bool Confirmado);
