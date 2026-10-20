using Llero.Api.Errores;
using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Errores;

public class ManejadorDeExcepcionesDeDominioTests
{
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
    public void CrearDetalle_RolRequerido_Es400ConElRolQueFalta()
    {
        var excepcion = new RolRequeridoException(TipoVinculo.Profesional);

        var detalle = ManejadorDeExcepcionesDeDominio.CrearDetalle(excepcion);

        Assert.Equal(StatusCodes.Status400BadRequest, detalle.Status);
        Assert.Equal("Profesional", detalle.Extensions["rolRequerido"]);
    }
}
