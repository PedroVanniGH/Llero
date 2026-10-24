using System.Net;
using System.Text;
using System.Text.Json;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.Tests.Servicios;

public class ServicioPastillerosTests : IDisposable
{
    private static readonly Guid Perfil = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Pastillero = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Casillero = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Medicamento = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private const string JsonPastillero = """
        {"id":"22222222-2222-2222-2222-222222222222","perfilId":"11111111-1111-1111-1111-111111111111",
        "nombre":"Prueba","diseno":"Tiras","modalidad":"Diario",
        "distribucion":{"tipo":"Generada","forma":"Rectangular","acomodo":"Secuencial","filas":1,"columnas":1,
        "capacidad":1,"lugaresLibres":0,"posiciones":[{"casilleroId":"33333333-3333-3333-3333-333333333333","fila":0,"columna":0}]},
        "momentos":[{"id":"55555555-5555-5555-5555-555555555555","parte":"Manana","horaConfigurada":"08:00:00"}],
        "casilleros":[{"id":"33333333-3333-3333-3333-333333333333","dia":null,
        "momentoId":"55555555-5555-5555-5555-555555555555","medicamentos":[{
        "id":"44444444-4444-4444-4444-444444444444","perfilId":"11111111-1111-1111-1111-111111111111",
        "nombre":"Pastilla","dosis":"1 unidad","color":"#AABBCC","forma":"Redonda","intervaloHoras":null,
        "tomasPorJornada":null,"diasDeLaSemana":["Monday"],"fechaInicio":"2026-10-20","fechaFin":null,
        "stock":10,"umbralReposicion":2,"indicaciones":""}]}]}
        """;

    private readonly HttpSimulado _simulado = new();
    private readonly ActualizadorAlarmasSimulado _alarmas = new();
    private readonly HttpClient _http;
    private readonly IServicioPastilleros _servicio;

    public ServicioPastillerosTests()
    {
        _http = new HttpClient(_simulado) { BaseAddress = new Uri("https://llero.test/") };
        _servicio = new ServicioPastilleros(new ClienteApi(_http, new AutenticacionSimulada()), _alarmas);
    }

    [Theory]
    [InlineData("listar", "GET", "")]
    [InlineData("obtener", "GET", "/{p}")]
    [InlineData("crear", "POST", "")]
    [InlineData("diseno", "PUT", "/{p}/diseno")]
    [InlineData("personalizar", "PUT", "/{p}/distribucion/personalizada")]
    [InlineData("generada", "DELETE", "/{p}/distribucion/personalizada")]
    [InlineData("modalidad", "PUT", "/{p}/modalidad")]
    [InlineData("agregar-momento", "POST", "/{p}/momentos/Manana")]
    [InlineData("hora", "PUT", "/{p}/momentos/Manana/hora")]
    [InlineData("quitar-momento", "DELETE", "/{p}/momentos/Manana")]
    [InlineData("agregar-pastilla", "POST", "/{p}/casilleros/{c}/medicamentos/{m}")]
    [InlineData("quitar-pastilla", "DELETE", "/{p}/casilleros/{c}/medicamentos/{m}")]
    public async Task Operaciones_UsanRutaVerboJwtYCuerpoDeLaApi(string operacion, string metodo, string sufijo)
    {
        _simulado.Responder = async pedido =>
        {
            var ruta = $"/api/perfiles/{Perfil}/pastilleros" + sufijo
                .Replace("{p}", Pastillero.ToString()).Replace("{c}", Casillero.ToString()).Replace("{m}", Medicamento.ToString());
            Assert.Equal(metodo, pedido.Method.Method);
            Assert.Equal(ruta, pedido.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", pedido.Headers.Authorization!.Scheme);
            Assert.Equal("token-de-prueba", pedido.Headers.Authorization.Parameter);

            if (operacion is "crear" or "diseno" or "personalizar" or "modalidad" or "agregar-momento" or "hora")
            {
                using var json = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync());
                var cuerpo = json.RootElement;
                if (operacion == "crear")
                {
                    Assert.Equal("Prueba", cuerpo.GetProperty("nombre").GetString());
                    Assert.Equal("Tiras", cuerpo.GetProperty("diseno").GetString());
                    Assert.Equal("Diario", cuerpo.GetProperty("modalidad").GetString());
                    Assert.Equal("08:00:00", cuerpo.GetProperty("horas").GetProperty("Manana").GetString());
                }
                else if (operacion == "diseno")
                    Assert.Equal("Tiras", cuerpo.GetProperty("diseno").GetString());
                else if (operacion == "personalizar")
                {
                    Assert.Equal("Cuadrada", cuerpo.GetProperty("forma").GetString());
                    Assert.Equal(2, cuerpo.GetProperty("filas").GetInt32());
                    Assert.Equal(2, cuerpo.GetProperty("columnas").GetInt32());
                }
                else if (operacion == "modalidad")
                    Assert.Equal("Diario", cuerpo.GetProperty("modalidad").GetString());
                else
                    Assert.Equal("09:30:00", cuerpo.GetProperty("hora").GetString());
            }
            else
                Assert.Null(pedido.Content);

            return Respuesta(operacion == "listar" ? $"[{JsonPastillero}]" : JsonPastillero);
        };

        var resultado = operacion switch
        {
            "listar" => Assert.Single(await _servicio.ListarAsync(Perfil)),
            "obtener" => await _servicio.ObtenerAsync(Perfil, Pastillero),
            "crear" => await _servicio.CrearAsync(Perfil, new DatosCreacionPastillero("Prueba", DisenoPastillero.Tiras,
                ModalidadPastillero.Diario, new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new(8, 0) })),
            "diseno" => await _servicio.CambiarDisenoAsync(Perfil, Pastillero, DisenoPastillero.Tiras),
            "personalizar" => await _servicio.PersonalizarDistribucionAsync(
                Perfil, Pastillero, new DatosDistribucionPersonalizada(FormaPastillero.Cuadrada, 2, 2)),
            "generada" => await _servicio.UsarDistribucionGeneradaAsync(Perfil, Pastillero),
            "modalidad" => await _servicio.CambiarModalidadAsync(Perfil, Pastillero, ModalidadPastillero.Diario),
            "agregar-momento" => await _servicio.AgregarMomentoAsync(Perfil, Pastillero, ParteDelDia.Manana, new(9, 30)),
            "hora" => await _servicio.CambiarHoraAsync(Perfil, Pastillero, ParteDelDia.Manana, new(9, 30)),
            "quitar-momento" => await _servicio.QuitarMomentoAsync(Perfil, Pastillero, ParteDelDia.Manana),
            "agregar-pastilla" => await _servicio.AgregarMedicamentoAsync(Perfil, Pastillero, Casillero, Medicamento),
            "quitar-pastilla" => await _servicio.QuitarMedicamentoAsync(Perfil, Pastillero, Casillero, Medicamento),
            _ => throw new InvalidOperationException()
        };

        Assert.Equal(Pastillero, resultado.Id);
        Assert.Equal(1, _simulado.Pedidos);
        if (operacion is not ("listar" or "obtener" or "crear" or "diseno" or "personalizar" or "generada"))
            Assert.Equal(Perfil, Assert.Single(_alarmas.Actualizaciones));
    }

    [Fact]
    public async Task Obtener_ConservaIdentidadesYRelacionEntreMomentoCasilleroYPastilla()
    {
        _simulado.Responder = _ => Task.FromResult(Respuesta(JsonPastillero));

        var resultado = await _servicio.ObtenerAsync(Perfil, Pastillero);
        var momento = Assert.Single(resultado.Momentos);
        var casillero = Assert.Single(resultado.Casilleros);
        var medicamento = Assert.Single(casillero.Medicamentos);

        Assert.Equal(Perfil, resultado.PerfilId);
        Assert.Equal(ModalidadPastillero.Diario, resultado.Modalidad);
        Assert.NotNull(resultado.Distribucion);
        Assert.Equal(TipoDistribucionPastillero.Generada, resultado.Distribucion.Tipo);
        Assert.Equal(Casillero, Assert.Single(resultado.Distribucion.Posiciones).CasilleroId);
        Assert.Equal(new TimeOnly(8, 0), momento.HoraConfigurada);
        Assert.Equal(ParteDelDia.Manana, momento.Parte);
        Assert.Equal(momento.Id, casillero.MomentoId);
        Assert.Equal(Casillero, casillero.Id);
        Assert.Null(casillero.Dia);
        Assert.Equal(Medicamento, medicamento.Id);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public async Task Listar_SinPastillero_DevuelveListaVacia()
    {
        _simulado.Responder = _ => Task.FromResult(Respuesta("[]"));

        Assert.Empty(await _servicio.ListarAsync(Perfil));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    public async Task CambiarModalidad_PropagaErrorSinReintentos(int estado)
    {
        _simulado.Responder = _ => Task.FromResult(Respuesta("""{"detail":"No se permite el cambio"}""", (HttpStatusCode)estado));

        var error = await Assert.ThrowsAsync<ErrorDeApiException>(() =>
            _servicio.CambiarModalidadAsync(Perfil, Pastillero, ModalidadPastillero.Diario));

        Assert.Equal(estado, error.Estado);
        Assert.Equal("No se permite el cambio", error.Message);
        Assert.Equal(1, _simulado.Pedidos);
        Assert.Empty(_alarmas.Actualizaciones);
    }

    [Fact]
    public async Task Borrar_Respuesta204_RetiraLaAgendaSoloDespuesDelExito()
    {
        _simulado.Responder = pedido =>
        {
            Assert.Equal(HttpMethod.Delete, pedido.Method);
            Assert.Equal($"/api/perfiles/{Perfil}/pastilleros/{Pastillero}", pedido.RequestUri!.AbsolutePath);
            Assert.Null(pedido.Content);
            Assert.Empty(_alarmas.PerfilesRetirados);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        };

        await _servicio.BorrarAsync(Perfil, Pastillero);

        Assert.Equal(Perfil, Assert.Single(_alarmas.PerfilesRetirados));
        Assert.Equal(1, _simulado.Pedidos);
    }

    [Theory]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    public async Task Borrar_Rechazado_NoRetiraAlarmasNiReintenta(int estado)
    {
        _simulado.Responder = _ => Task.FromResult(Respuesta("{}", (HttpStatusCode)estado));

        await Assert.ThrowsAsync<ErrorDeApiException>(() => _servicio.BorrarAsync(Perfil, Pastillero));

        Assert.Empty(_alarmas.PerfilesRetirados);
        Assert.Equal(1, _simulado.Pedidos);
    }

    private static HttpResponseMessage Respuesta(string contenido, HttpStatusCode estado = HttpStatusCode.OK) => new(estado)
    {
        Content = new StringContent(contenido, Encoding.UTF8, "application/json")
    };

    public void Dispose() => _http.Dispose();
}
