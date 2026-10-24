using Llero.Api.Controladores.Dtos;
using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Llero.Api.Tests.Controladores;

public class PastilleroDtoTests
{
    private static CrearMedicamentoDto Datos() => new(
        " Pastilla de prueba ", "1 unidad", "#aabbcc", FormaMedicamento.Redonda,
        null, null, [DayOfWeek.Monday], new DateOnly(2026, 10, 20), null, 10, 2, null);

    [Fact]
    public void Validacion_RechazaMomentoDesconocidoEnLasHoras()
    {
        var datos = new CrearPastilleroDto("Prueba", DisenoPastillero.Tiras, ModalidadPastillero.Diario,
            new Dictionary<ParteDelDia, TimeOnly> { [(ParteDelDia)99] = new(8, 0) });
        Assert.False(EsValido(datos));
    }

    [Fact]
    public void Validacion_RechazaDimensionesPersonalizadasFueraDelLimite()
    {
        var datos = new PersonalizarDistribucionPastilleroDto(FormaPastillero.Rectangular, 0, 7);

        Assert.False(EsValido(datos));
    }

    [Fact]
    public void Validacion_RechazaFormaPersonalizadaDesconocida()
    {
        var datos = new PersonalizarDistribucionPastilleroDto((FormaPastillero)99, 2, 7);

        Assert.False(EsValido(datos));
    }

    [Fact]
    public void PastilleroDto_IdentificaCasilleroMomentoYMedicamentoParaPoderOperar()
    {
        var perfilId = Guid.NewGuid();
        var medicamento = Datos().Crear(perfilId);
        var pastillero = new Pastillero(perfilId, "Prueba", DisenoPastillero.Tiras, ModalidadPastillero.Diario,
            new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new(8, 0) });
        pastillero.AgregarMedicamento(null, ParteDelDia.Manana, medicamento);

        var respuesta = PastilleroDto.Desde(pastillero);
        var momento = Assert.Single(respuesta.Momentos);
        var casillero = Assert.Single(respuesta.Casilleros);
        var pastilla = Assert.Single(casillero.Medicamentos);

        Assert.Equal(pastillero.Id, respuesta.Id);
        Assert.Equal(perfilId, respuesta.PerfilId);
        Assert.Equal(TipoDistribucionPastillero.Generada, respuesta.Distribucion.Tipo);
        Assert.Equal(1, respuesta.Distribucion.Filas);
        Assert.Equal(1, respuesta.Distribucion.Columnas);
        Assert.Equal(casillero.Id, Assert.Single(respuesta.Distribucion.Posiciones).CasilleroId);
        Assert.Equal(pastillero.Casilleros[0].Id, casillero.Id);
        Assert.Null(casillero.Dia);
        Assert.Equal(momento.Id, casillero.MomentoId);
        Assert.Equal(medicamento.Id, pastilla.Id);
        Assert.Equal(10, pastilla.Stock);
        Assert.Equal(medicamento.DiasDeLaSemana, pastilla.DiasDeLaSemana);
    }

    private static bool EsValido(object datos)
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddControllers();
        using var proveedor = servicios.BuildServiceProvider();
        var accion = new ActionContext(
            new DefaultHttpContext { RequestServices = proveedor }, new RouteData(), new ActionDescriptor());
        proveedor.GetRequiredService<IObjectModelValidator>().Validate(accion, null, string.Empty, datos);
        return accion.ModelState.IsValid;
    }
}
