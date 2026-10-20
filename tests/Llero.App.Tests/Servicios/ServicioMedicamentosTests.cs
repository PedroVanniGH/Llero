using System.Net;
using System.Text;
using System.Text.Json;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.Tests.Servicios;

public class ServicioMedicamentosTests : IDisposable
{
    private static readonly Guid PerfilId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid MedicamentoId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private const string JsonMedicamento = """
        {"id":"22222222-2222-2222-2222-222222222222","perfilId":"11111111-1111-1111-1111-111111111111",
        "nombre":"Prueba","dosis":"1 unidad","color":"#AABBCC","forma":"Redonda",
        "intervaloHoras":8,"tomasPorJornada":3,"diasDeLaSemana":["Monday","Friday"],
        "fechaInicio":"2026-10-20","fechaFin":null,"stock":10,"umbralReposicion":2,"indicaciones":"Texto"}
        """;

    private readonly HttpSimulado _httpSimulado = new();
    private readonly AutenticacionSimulada _autenticacion = new();
    private readonly ActualizadorAlarmasSimulado _alarmas = new();
    private readonly HttpClient _http;
    private readonly IServicioMedicamentos _servicio;

    public ServicioMedicamentosTests()
    {
        _http = new HttpClient(_httpSimulado) { BaseAddress = new Uri("https://llero.test/") };
        _servicio = new ServicioMedicamentos(new ClienteApi(_http, _autenticacion), _alarmas);
    }

    [Fact]
    public async Task Listar_UsaPerfilYJwtYLeeFechasEnumsYStock()
    {
        _httpSimulado.Responder = pedido =>
        {
            Assert.Equal(HttpMethod.Get, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos", pedido.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", pedido.Headers.Authorization!.Scheme);
            Assert.Equal("token-de-prueba", pedido.Headers.Authorization.Parameter);
            return Task.FromResult(Respuesta($"[{JsonMedicamento}]"));
        };

        var medicamento = Assert.Single(await _servicio.ListarAsync(PerfilId));

        Assert.Equal(MedicamentoId, medicamento.Id);
        Assert.Equal(PerfilId, medicamento.PerfilId);
        Assert.Equal(FormaMedicamento.Redonda, medicamento.Forma);
        Assert.Equal(new[] { DayOfWeek.Monday, DayOfWeek.Friday }, medicamento.DiasDeLaSemana);
        Assert.Equal(new DateOnly(2026, 10, 20), medicamento.FechaInicio);
        Assert.Null(medicamento.FechaFin);
        Assert.Equal(10, medicamento.Stock);
        Assert.Equal(8, medicamento.IntervaloHoras);
        Assert.Equal(3, medicamento.TomasPorJornada);
    }

    [Fact]
    public async Task Obtener_UsaAmbosIdentificadores()
    {
        _httpSimulado.Responder = pedido =>
        {
            Assert.Equal(HttpMethod.Get, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos/{MedicamentoId}", pedido.RequestUri!.AbsolutePath);
            return Task.FromResult(Respuesta(JsonMedicamento));
        };

        Assert.Equal(MedicamentoId, (await _servicio.ObtenerAsync(PerfilId, MedicamentoId)).Id);
    }

    [Fact]
    public async Task Crear_EnviaStockInicialYProgramacionComoJsonCompatible()
    {
        _httpSimulado.Responder = async pedido =>
        {
            Assert.Equal(HttpMethod.Post, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos", pedido.RequestUri!.AbsolutePath);
            using var json = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync());
            var cuerpo = json.RootElement;
            Assert.Equal("Prueba", cuerpo.GetProperty("nombre").GetString());
            Assert.Equal("Redonda", cuerpo.GetProperty("forma").GetString());
            Assert.Equal("Monday", cuerpo.GetProperty("diasDeLaSemana")[0].GetString());
            Assert.Equal("2026-10-20", cuerpo.GetProperty("fechaInicio").GetString());
            Assert.Equal(JsonValueKind.Null, cuerpo.GetProperty("fechaFin").ValueKind);
            Assert.Equal(10, cuerpo.GetProperty("stock").GetInt32());
            Assert.Equal(8, cuerpo.GetProperty("intervaloHoras").GetInt32());
            Assert.Equal(3, cuerpo.GetProperty("tomasPorJornada").GetInt32());
            Assert.False(cuerpo.TryGetProperty("tipo", out _));
            return Respuesta(JsonMedicamento, HttpStatusCode.Created);
        };
        var datos = new DatosCreacionMedicamento("Prueba", "1 unidad", "#AABBCC", FormaMedicamento.Redonda,
            8, 3, [DayOfWeek.Monday, DayOfWeek.Friday], new DateOnly(2026, 10, 20), null, 10, 2, "Texto");

        Assert.Equal(MedicamentoId, (await _servicio.CrearAsync(PerfilId, datos)).Id);
    }

    [Fact]
    public async Task Modificar_EnviaSoloLosSeisDatosEditables()
    {
        _httpSimulado.Responder = async pedido =>
        {
            Assert.Equal(HttpMethod.Put, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos/{MedicamentoId}", pedido.RequestUri!.AbsolutePath);
            using var json = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync());
            var cuerpo = json.RootElement;
            Assert.Equal(6, cuerpo.EnumerateObject().Count());
            Assert.Equal("Prueba", cuerpo.GetProperty("nombre").GetString());
            Assert.Equal("1 unidad", cuerpo.GetProperty("dosis").GetString());
            Assert.Equal("#AABBCC", cuerpo.GetProperty("color").GetString());
            Assert.Equal("Redonda", cuerpo.GetProperty("forma").GetString());
            Assert.Equal(2, cuerpo.GetProperty("umbralReposicion").GetInt32());
            Assert.Equal("Texto", cuerpo.GetProperty("indicaciones").GetString());
            return Respuesta(JsonMedicamento);
        };
        var datos = new DatosModificacionMedicamento("Prueba", "1 unidad", "#AABBCC", FormaMedicamento.Redonda, 2, "Texto");

        Assert.Equal(MedicamentoId, (await _servicio.ModificarAsync(PerfilId, MedicamentoId, datos)).Id);
    }

    [Fact]
    public async Task CargarStock_EnviaIncrementoYUsaElTotalDevueltoPorElServidor()
    {
        _httpSimulado.Responder = async pedido =>
        {
            Assert.Equal(HttpMethod.Post, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos/{MedicamentoId}/stock", pedido.RequestUri!.AbsolutePath);
            using var json = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync());
            Assert.Single(json.RootElement.EnumerateObject());
            Assert.Equal(5, json.RootElement.GetProperty("cantidad").GetInt32());
            return Respuesta(JsonMedicamento.Replace("\"stock\":10", "\"stock\":42"));
        };

        Assert.Equal(42, (await _servicio.CargarStockAsync(PerfilId, MedicamentoId, 5)).Stock);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    public async Task CargarStock_ErrorDeApi_PropagaMensajeYEstadoSinReintentar(int estado)
    {
        _httpSimulado.Responder = _ => Task.FromResult(Respuesta(
            """{"detail":"Mensaje para el usuario"}""", (HttpStatusCode)estado));

        var error = await Assert.ThrowsAsync<ErrorDeApiException>(() => _servicio.CargarStockAsync(PerfilId, MedicamentoId, 5));

        Assert.Equal(estado, error.Estado);
        Assert.Equal("Mensaje para el usuario", error.Message);
        Assert.Equal(1, _httpSimulado.Pedidos);
    }

    [Fact]
    public async Task Obtener_TokenRechazado_CierraLaSesion()
    {
        _httpSimulado.Responder = _ => Task.FromResult(Respuesta("{}", HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<SesionVencidaException>(() => _servicio.ObtenerAsync(PerfilId, MedicamentoId));

        Assert.Null(_autenticacion.SesionActual);
    }

    [Fact]
    public async Task Listar_SinSesion_NoEnviaElPedido()
    {
        _autenticacion.CerrarSesion();

        await Assert.ThrowsAsync<SesionVencidaException>(() => _servicio.ListarAsync(PerfilId));

        Assert.Equal(0, _httpSimulado.Pedidos);
    }

    [Fact]
    public async Task CargarStock_SinConexion_NoReenviaLaCarga()
    {
        _httpSimulado.Responder = _ => throw new HttpRequestException("Sin red de prueba");

        var error = await Assert.ThrowsAsync<ErrorDeApiException>(() => _servicio.CargarStockAsync(PerfilId, MedicamentoId, 5));

        Assert.Null(error.Estado);
        Assert.Equal(1, _httpSimulado.Pedidos);
    }

    [Fact]
    public async Task Borrar_Respuesta204_RetiraAlarmasDespuesDeConfirmarLaBaja()
    {
        _httpSimulado.Responder = pedido =>
        {
            Assert.Equal(HttpMethod.Delete, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos/{MedicamentoId}", pedido.RequestUri!.AbsolutePath);
            Assert.Empty(_alarmas.Retirados);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        };

        await _servicio.BorrarAsync(PerfilId, MedicamentoId);

        Assert.Equal((PerfilId, MedicamentoId), Assert.Single(_alarmas.Retirados));
    }

    [Fact]
    public async Task Borrar_Rechazado_NoRetiraAlarmas()
    {
        _httpSimulado.Responder = _ => Task.FromResult(Respuesta("{}", HttpStatusCode.Forbidden));

        await Assert.ThrowsAsync<ErrorDeApiException>(() => _servicio.BorrarAsync(PerfilId, MedicamentoId));

        Assert.Empty(_alarmas.Retirados);
    }

    [Fact]
    public async Task ModificarProgramacion_EnviaContratoYRefrescaAlarmasDespuesDeGuardar()
    {
        _httpSimulado.Responder = async pedido =>
        {
            Assert.Equal(HttpMethod.Put, pedido.Method);
            Assert.Equal($"/api/perfiles/{PerfilId}/medicamentos/{MedicamentoId}/programacion", pedido.RequestUri!.AbsolutePath);
            Assert.Empty(_alarmas.Actualizaciones);
            using var json = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync());
            Assert.Equal(8, json.RootElement.GetProperty("intervaloHoras").GetInt32());
            Assert.Equal(3, json.RootElement.GetProperty("tomasPorJornada").GetInt32());
            return Respuesta(JsonMedicamento);
        };
        await _servicio.ModificarProgramacionAsync(PerfilId, MedicamentoId,
            new DatosProgramacionMedicamento(8, 3, [DayOfWeek.Monday], new DateOnly(2026, 10, 20), null));
        Assert.Equal(PerfilId, Assert.Single(_alarmas.Actualizaciones));
    }

    private static HttpResponseMessage Respuesta(string json, HttpStatusCode estado = HttpStatusCode.OK) => new(estado)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    public void Dispose() => _http.Dispose();
}
