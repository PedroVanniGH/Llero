using System.Net;
using System.Text;
using System.Text.Json;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.Tests.Servicios;

public class ServicioPlantillasTests
{
    [Theory]
    [InlineData("listar")]
    [InlineData("guardar")]
    [InlineData("aplicar")]
    public async Task Operacion_UsaContratoYActualizaAlarmasSoloAlAplicar(string operacion)
    {
        var perfil = Guid.NewGuid(); var plantilla = Guid.NewGuid(); var pastillero = Guid.NewGuid();
        var alarmas = new ActualizadorAlarmasSimulado();
        using var simulado = new HttpSimulado();
        using var http = new HttpClient(simulado) { BaseAddress = new Uri("https://llero.test/") };
        var servicio = new ServicioPlantillas(new ClienteApi(http, new AutenticacionSimulada()), alarmas);
        simulado.Responder = async pedido =>
        {
            Assert.Equal("Bearer", pedido.Headers.Authorization!.Scheme);
            Assert.Equal(operacion == "listar" ? HttpMethod.Get : HttpMethod.Post, pedido.Method);
            Assert.Equal($"/api/perfiles/{perfil}/plantillas" + (operacion == "aplicar" ? $"/{plantilla}/aplicar" : ""),
                pedido.RequestUri!.AbsolutePath);
            Assert.Empty(alarmas.Actualizaciones);
            if (operacion != "listar")
            {
                using var cuerpo = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync());
                Assert.Equal(pastillero, cuerpo.RootElement.GetProperty("pastilleroId").GetGuid());
                if (operacion == "guardar") Assert.Equal("Semana", cuerpo.RootElement.GetProperty("nombre").GetString());
            }
            var json = operacion switch
            {
                "listar" => "[]",
                "guardar" => $$"""{"id":"{{plantilla}}","perfilId":"{{perfil}}","nombre":"Semana","diseno":"Tiras","modalidad":"Diario","momentos":[],"colocaciones":[]}""",
                _ => $$"""{"id":"{{pastillero}}","perfilId":"{{perfil}}","nombre":"Prueba","diseno":"Tiras","modalidad":"Diario","momentos":[],"casilleros":[]}"""
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        };
        if (operacion == "listar") Assert.Empty(await servicio.ListarAsync(perfil));
        else if (operacion == "guardar") Assert.Equal(plantilla, (await servicio.GuardarAsync(perfil, pastillero, "Semana")).Id);
        else Assert.Equal(pastillero, (await servicio.AplicarAsync(perfil, plantilla, pastillero)).Id);
        Assert.Equal(operacion == "aplicar" ? 1 : 0, alarmas.Actualizaciones.Count);
    }
}
