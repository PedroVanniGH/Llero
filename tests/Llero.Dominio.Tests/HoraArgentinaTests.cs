using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Tests;

public class HoraArgentinaTests
{
    [Fact]
    public void AUtc_SumaTresHorasYMarcaComoUtc()
    {
        var utc = HoraArgentina.AUtc(new DateOnly(2026, 10, 5), new TimeOnly(12, 0));

        Assert.Equal(new DateTime(2026, 10, 5, 15, 0, 0), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    [Fact]
    public void AUtc_DeNocheEnArgentina_EsElDiaSiguienteEnUtc()
    {
        var utc = HoraArgentina.AUtc(new DateOnly(2026, 10, 5), new TimeOnly(22, 0));

        Assert.Equal(new DateTime(2026, 10, 6, 1, 0, 0), utc);
    }

    [Fact]
    public void ALocal_RestaTresHorasYNoLaMarcaComoUtc()
    {
        var local = HoraArgentina.ALocal(new DateTime(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 10, 5, 12, 0, 0), local);
        Assert.Equal(DateTimeKind.Unspecified, local.Kind);
    }

    [Fact]
    public void ALocal_DeshaceAUtc()
    {
        var fecha = new DateOnly(2026, 10, 5);
        var hora = new TimeOnly(23, 30);

        var local = HoraArgentina.ALocal(HoraArgentina.AUtc(fecha, hora));

        Assert.Equal(fecha.ToDateTime(hora), local);
    }

    // Caso del Issue #18: el servidor corre en UTC y no tiene que adelantarse 3 horas.
    [Fact]
    public void TomaDeLas12EnArgentina_ServidorEnUtc_SoloSePuedeMarcarALas12Argentinas()
    {
        var medicamento = new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Pastilla, "Ibuprofeno", "400 mg", "#FF8800", FormaMedicamento.Redonda,
            intervaloHoras: null, tomasPorJornada: null, new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1), fechaFin: null, stock: 10, umbralReposicion: 3, indicaciones: "");
        var jornada = new DateOnly(2026, 10, 5);
        var toma = new Toma(medicamento, HoraArgentina.AUtc(jornada, new TimeOnly(12, 0)), jornada, ParteDelDia.Mediodia, 1);

        // 12:05 UTC son las 09:05 en Argentina: faltan 3 horas.
        var antesDeTiempo = new DateTime(2026, 10, 5, 12, 5, 0, DateTimeKind.Utc);
        Assert.False(ReglasConfirmacionToma.EstaDentroDelRango(toma.FechaHoraProgramada, antesDeTiempo));

        // 15:05 UTC son las 12:05 en Argentina: está dentro de los 15 minutos.
        var aTiempo = new DateTime(2026, 10, 5, 15, 5, 0, DateTimeKind.Utc);
        toma.Confirmar(EstadoToma.Tomada, aTiempo);
        Assert.Equal(EstadoToma.Tomada, toma.Estado);
    }

    [Fact]
    public void Hoy_DespuesDeMedianocheUtcPeroAntesEnArgentina_DevuelveElDiaAnterior()
    {
        // 6/10 a la 01:00 UTC son las 22:00 del 5/10 en Argentina.
        var utc = new DateTime(2026, 10, 6, 1, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateOnly(2026, 10, 5), HoraArgentina.Hoy(utc));
    }

    [Fact]
    public void Hoy_DeDia_DevuelveElMismoDia()
    {
        var utc = new DateTime(2026, 10, 6, 15, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateOnly(2026, 10, 6), HoraArgentina.Hoy(utc));
    }

    [Fact]
    public void TomaFueraDeRango_ElMensajeMuestraLaHoraArgentina()
    {
        var programadaUtc = new DateTime(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc);

        var excepcion = new TomaFueraDeRangoException(programadaUtc, programadaUtc.AddHours(1), 15);

        Assert.Contains("de las 12:00", excepcion.Message);
    }
}
