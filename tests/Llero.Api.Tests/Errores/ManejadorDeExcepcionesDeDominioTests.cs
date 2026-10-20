using Llero.Api.Errores;
using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Llero.Api.Tests.Errores;

public class ManejadorDeExcepcionesDeDominioTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TryHandle_ConflictoSerializable_Devuelve409SinExponerSql(int envolturas)
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddProblemDetails();
        using var proveedor = servicios.BuildServiceProvider();
        var contexto = new DefaultHttpContext { RequestServices = proveedor };
        contexto.Request.Headers.Accept = "application/problem+json";
        using var cuerpo = new MemoryStream();
        contexto.Response.Body = cuerpo;
        var tecnico = new PostgresException("detalle SQL privado", "ERROR", "ERROR", PostgresErrorCodes.SerializationFailure);
        Exception error = envolturas == 0 ? tecnico : new DbUpdateException("Error al guardar", tecnico);
        if (envolturas == 2)
            error = new InvalidOperationException("El proveedor lo considera transitorio", error);
        var manejador = new ManejadorDeExcepcionesDeDominio(
            proveedor.GetRequiredService<IProblemDetailsService>());

        Assert.True(await manejador.TryHandleAsync(contexto, error, default));

        Assert.Equal(StatusCodes.Status409Conflict, contexto.Response.StatusCode);
        Assert.DoesNotContain("detalle SQL privado", System.Text.Encoding.UTF8.GetString(cuerpo.ToArray()));
    }

    [Fact]
    public void CrearDetalle_MedicamentoDeBaja_EsConflicto409()
    {
        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(new MedicamentoDeBajaException());

        Assert.Equal(StatusCodes.Status409Conflict, detalle.Status);
        Assert.Equal(new MedicamentoDeBajaException().Message, detalle.Detail);
    }

    [Fact]
    public void CrearDetalle_ConflictoDeConcurrencia_Es409SinExponerElErrorTecnico()
    {
        var excepcion = new DbUpdateConcurrencyException("Detalle interno de SQL que no debe publicarse.");

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status409Conflict, detalle.Status);
        Assert.Contains("Actualizá", detalle.Detail);
        Assert.DoesNotContain(excepcion.Message, detalle.Detail!);
    }

    [Fact]
    public void CrearDetalle_DatoInvalido_Es400ConElMensaje()
    {
        var excepcion = new DatoInvalidoException("El nombre del perfil es obligatorio.");

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status400BadRequest, detalle.Status);
        Assert.Equal("El nombre del perfil es obligatorio.", detalle.Detail);
    }

    [Fact]
    public void CrearDetalle_OtraExcepcionDeDominio_Es400()
    {
        // Cualquier excepción de dominio sin un caso propio cae en el 400 genérico.
        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(new VinculoDuplicadoException());

        Assert.Equal(StatusCodes.Status400BadRequest, detalle.Status);
        Assert.Equal(new VinculoDuplicadoException().Message, detalle.Detail);
    }

    [Fact]
    public void CrearDetalle_AccionNoPermitida_Es403()
    {
        var excepcion = new AccionNoPermitidaException("Solo el titular puede hacer esto.");

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status403Forbidden, detalle.Status);
        Assert.Equal("Solo el titular puede hacer esto.", detalle.Detail);
    }

    [Fact]
    public void CrearDetalle_ConfirmacionRequerida_Es409ConLosPerfilesAfectados()
    {
        var excepcion = new ConfirmacionRequeridaException(TipoVinculo.Cuidador, ["Juan", "María"]);

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status409Conflict, detalle.Status);
        Assert.Equal("Cuidador", detalle.Extensions["rol"]);
        Assert.Equal(["Juan", "María"], (IReadOnlyList<string>)detalle.Extensions["perfilesAfectados"]!);
    }

    [Fact]
    public void CrearDetalle_IntervaloMasCorto_Es409ConElIntervalo()
    {
        var excepcion = new IntervaloMasCortoException(8);

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status409Conflict, detalle.Status);
        Assert.Equal(excepcion.Message, detalle.Detail);
        Assert.Equal(8, detalle.Extensions["intervaloHoras"]);
    }

    [Fact]
    public void CrearDetalle_TransicionDeEstadoInvalida_Es409()
    {
        // La toma cambió de estado (por ejemplo, el cron la marcó Sin confirmar): es un conflicto, no un dato mal escrito.
        var excepcion = new TransicionDeEstadoInvalidaException(EstadoToma.Tomada, EstadoToma.Pospuesta);

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status409Conflict, detalle.Status);
        Assert.Equal(excepcion.Message, detalle.Detail);
    }

    [Fact]
    public void CrearDetalle_TomaYaRespondida_Es409()
    {
        var excepcion = new TomaYaRespondidaException();

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status409Conflict, detalle.Status);
        Assert.Equal(excepcion.Message, detalle.Detail);
    }

    [Fact]
    public void CrearDetalle_RolRequerido_Es400ConElRolQueFalta()
    {
        var excepcion = new RolRequeridoException(TipoVinculo.Profesional);

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status400BadRequest, detalle.Status);
        Assert.Equal("Profesional", detalle.Extensions["rolRequerido"]);
    }
}
