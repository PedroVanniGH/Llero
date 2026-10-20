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

public class MedicamentoEntradaDtoTests
{
    private static CrearMedicamentoDto Datos() => new(
        " Pastilla de prueba ", "1 unidad", "#aabbcc", FormaMedicamento.Redonda,
        null, null, [DayOfWeek.Monday], new DateOnly(2026, 10, 20), null, 10, 2, null);

    [Fact]
    public void CrearMedicamento_UsaElPerfilDeLaRutaYElTipoPastilla()
    {
        var perfilId = Guid.NewGuid();
        var medicamento = Datos().Crear(perfilId);

        Assert.Equal(perfilId, medicamento.PerfilId);
        Assert.Equal(TipoMedicamento.Pastilla, medicamento.Tipo);
        Assert.Equal("Pastilla de prueba", medicamento.Nombre);
        Assert.Equal("#AABBCC", medicamento.Color);
        Assert.Equal(string.Empty, medicamento.Indicaciones);
    }

    [Fact]
    public void CrearMedicamento_DelegaLaReglaDeJornadaAlDominio()
    {
        var datos = Datos() with { IntervaloHoras = 8, TomasPorJornada = 4 };
        Assert.Throws<DatoInvalidoException>(() => datos.Crear(Guid.NewGuid()));
    }

    [Fact]
    public void Validacion_RechazaDiasQueNoExisten()
    {
        var datos = Datos() with { DiasDeLaSemana = [(DayOfWeek)99] };
        Assert.False(EsValido(datos));
    }

    [Fact]
    public void Validacion_RechazaNombreMayorQueLaColumna()
    {
        Assert.False(EsValido(Datos() with { Nombre = new string('a', 201) }));
    }

    [Fact]
    public void Validacion_RechazaFormaNumericaDesconocida()
    {
        Assert.False(EsValido(Datos() with { Forma = (FormaMedicamento)99 }));
    }

    [Fact]
    public void Validacion_RechazaCantidadDeTomasQuePodriaDesbordarLaMultiplicacion()
    {
        Assert.False(EsValido(Datos() with { IntervaloHoras = 24, TomasPorJornada = int.MaxValue }));
    }

    [Fact]
    public void Validacion_ModificarAceptaDatosDescriptivosSinStockNiProgramacion()
    {
        var datos = new ModificarMedicamentoDto("Nombre", "Dosis", "#AABBCC", FormaMedicamento.Redonda, 0, null);

        Assert.True(EsValido(datos));
    }

    [Fact]
    public void Validacion_ModificarRechazaNombreVacio()
    {
        var datos = new ModificarMedicamentoDto(" ", "Dosis", "#AABBCC", FormaMedicamento.Redonda, 3, null);

        Assert.False(EsValido(datos));
    }

    [Fact]
    public void Validacion_ModificarRechazaUmbralNegativo()
    {
        var datos = new ModificarMedicamentoDto("Nombre", "Dosis", "#AABBCC", FormaMedicamento.Redonda, -1, null);

        Assert.False(EsValido(datos));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validacion_CargarStockRechazaCantidadAusenteOCeroONegativa(int? cantidad)
    {
        Assert.False(EsValido(new CargarStockDto(cantidad)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public void Validacion_CargarStockAceptaCantidadPositiva(int cantidad)
    {
        Assert.True(EsValido(new CargarStockDto(cantidad)));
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
