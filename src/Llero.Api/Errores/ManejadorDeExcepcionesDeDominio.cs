using Llero.Dominio.Excepciones;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Llero.Api.Errores;

/// <summary>
/// Convierte las excepciones del dominio en respuestas HTTP con formato ProblemDetails, en un solo lugar
/// para toda la API: ningún controlador necesita try/catch. Las excepciones que no son del dominio
/// no se tocan y siguen siendo un 500 (error del servidor).
/// </summary>
public class ManejadorDeExcepcionesDeDominio : IExceptionHandler
{
    private readonly IProblemDetailsService _detallesDeProblema;

    public ManejadorDeExcepcionesDeDominio(IProblemDetailsService detallesDeProblema)
    {
        _detallesDeProblema = detallesDeProblema;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext contexto,
        Exception excepcion,
        CancellationToken cancelacion)
    {
        // false = "no es mía": ASP.NET sigue con el manejo por defecto (500).
        if (excepcion is not DominioException excepcionDeDominio)
            return false;

        var detalle = CrearDetalle(excepcionDeDominio);
        contexto.Response.StatusCode = detalle.Status!.Value;

        return await _detallesDeProblema.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = detalle,
            Exception = excepcion
        });
    }

    /// <summary>
    /// Decide el código HTTP y el contenido según el tipo de excepción. Es estático y no usa HTTP,
    /// así se puede testear directamente.
    /// </summary>
    public static ProblemDetails CrearDetalle(DominioException excepcion)
    {
        // El orden importa: primero los casos particulares y al final la base (DominioException).
        var detalle = excepcion switch
        {
            AccionNoPermitidaException => new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Acción no permitida"
            },
            ConfirmacionRequeridaException confirmacion => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Hace falta confirmar",
                // La App usa estos datos para armar el cartel con los nombres.
                Extensions =
                {
                    ["rol"] = confirmacion.Rol.ToString(),
                    ["perfilesAfectados"] = confirmacion.PerfilesAfectados
                }
            },
            IntervaloMasCortoException intervaloMasCorto => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Hace falta confirmar",
                // Si el usuario acepta, la App repite el pedido con confirmado = true.
                Extensions = { ["intervaloHoras"] = intervaloMasCorto.IntervaloHoras }
            },
            TransicionDeEstadoInvalidaException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "La toma cambió de estado"
            },
            TomaYaRespondidaException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "La toma ya tiene respuesta"
            },
            RolRequeridoException rolRequerido => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Falta un rol",
                // La App puede ofrecer agregar este rol directamente.
                Extensions = { ["rolRequerido"] = rolRequerido.RolRequerido.ToString() }
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dato inválido"
            }
        };

        // El mensaje de la excepción ya está escrito para el usuario: va tal cual.
        detalle.Detail = excepcion.Message;
        return detalle;
    }
}
