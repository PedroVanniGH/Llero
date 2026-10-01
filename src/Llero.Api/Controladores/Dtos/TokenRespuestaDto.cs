namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Respuesta de registro e ingreso. La app guarda el token en SecureStorage y usa
/// "Expira" (UTC) para saber cuándo tiene que volver a pedir el login.
/// </summary>
public record TokenRespuestaDto(string Token, DateTime Expira, string Email, string Nombre);
