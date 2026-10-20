using Llero.Dominio.Excepciones;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Llero.Api.Errores;

/// <summary>
/// Convierte las excepciones del dominio en respuestas HTTP con formato ProblemDetails, en un solo lugar
/// para toda la API: ningún controlador necesita try/catch. También traduce conflictos
/// de concurrencia de EF a 409. Las demás excepciones siguen siendo un 500.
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
        ProblemDetails detalle;
        if (excepcion is DbUpdateConcurrencyException conflicto)
            detalle = CrearDetalle(conflicto);
        else if (EsConflictoDePersistencia(excepcion))
            detalle = CrearDetalle(new DbUpdateConcurrencyException());
        else if (excepcion is DominioException excepcionDeDominio)
            detalle = CrearDetalle(excepcionDeDominio);
        else
            // false = "no es mía": ASP.NET sigue con el manejo por defecto (500).
            return false;

        contexto.Response.StatusCode = detalle.Status!.Value;

        return await _detallesDeProblema.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = detalle,
            Exception = excepcion
        });
    }

    private static bool EsConflictoDePersistencia(Exception excepcion)
    {
        // El proveedor puede envolver 40001 en DbUpdateException y luego InvalidOperationException.
        for (Exception? actual = excepcion; actual is not null; actual = actual.InnerException)
            if (actual is PostgresException error && (error.SqlState == PostgresErrorCodes.SerializationFailure
                || (error.SqlState == PostgresErrorCodes.UniqueViolation
                    && error.ConstraintName?.StartsWith("IX_Tomas_", StringComparison.Ordinal) == true)))
                return true;

        return false;
    }

    /// <summary>No expone el mensaje técnico de EF ni reintenta automáticamente una carga.</summary>
    public static ProblemDetails CrearDetalle(DbUpdateConcurrencyException excepcion) => new()
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Los datos cambiaron",
        Detail = "Otra operación modificó los datos. Actualizá los datos antes de volver a intentarlo."
    };

    /// <summary>
    /// Decide el código HTTP y el contenido según el tipo de excepción. Es estático y no usa HTTP,
    /// así se puede testear directamente.
    /// </summary>
    public static ProblemDetails CrearDetalle(DominioException excepcion)
    {
        // El orden importa: primero los casos particulares y al final la base (DominioException).
        var detalle = excepcion switch
        {
            MedicamentoDeBajaException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Medicamento dado de baja"
            },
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
