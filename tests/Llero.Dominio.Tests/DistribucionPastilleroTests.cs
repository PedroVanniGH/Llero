using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class DistribucionPastilleroTests
{
    [Fact]
    public void Generada_Semanal_PoneDiasEnColumnasYMomentosEnFilas()
    {
        var pastillero = Semanal(ParteDelDia.Manana, ParteDelDia.Noche);

        var distribucion = pastillero.ObtenerDistribucion();

        Assert.Equal(TipoDistribucionPastillero.Generada, distribucion.Tipo);
        Assert.Equal(AcomodoPastillero.DiasEnColumnas, distribucion.Acomodo);
        Assert.Equal(2, distribucion.Filas);
        Assert.Equal(7, distribucion.Columnas);
        Assert.Equal(14, distribucion.Capacidad);
        Assert.Equal(0, distribucion.LugaresLibres);
        Assert.Equal((0, 0), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Manana));
        Assert.Equal((1, 6), PosicionDe(pastillero, DayOfWeek.Sunday, ParteDelDia.Noche));
    }

    [Fact]
    public void Generada_Diario_AcomodaLosMomentosEnUnaFila()
    {
        var pastillero = Diario(ParteDelDia.Manana, ParteDelDia.Tarde, ParteDelDia.Noche);

        var distribucion = pastillero.ObtenerDistribucion();

        Assert.Equal(AcomodoPastillero.Secuencial, distribucion.Acomodo);
        Assert.Equal(1, distribucion.Filas);
        Assert.Equal(3, distribucion.Columnas);
        Assert.Equal((0, 2), PosicionDe(pastillero, null, ParteDelDia.Noche));
    }

    [Fact]
    public void Personalizada_ConSieteFilas_InterpretaDiasEnFilas()
    {
        var pastillero = Semanal(ParteDelDia.Manana, ParteDelDia.Noche);

        pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 7, 2);

        var distribucion = pastillero.ObtenerDistribucion();
        Assert.Equal(TipoDistribucionPastillero.Personalizada, distribucion.Tipo);
        Assert.Equal(AcomodoPastillero.DiasEnFilas, distribucion.Acomodo);
        Assert.Equal((0, 0), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Manana));
        Assert.Equal((0, 1), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Noche));
        Assert.Equal((6, 1), PosicionDe(pastillero, DayOfWeek.Sunday, ParteDelDia.Noche));
    }

    [Fact]
    public void Personalizada_SinEjesSuficientes_UsaRecorridoSecuencial()
    {
        var pastillero = Semanal(ParteDelDia.Manana, ParteDelDia.Noche);

        pastillero.PersonalizarDistribucion(FormaPastillero.Cuadrada, 4, 4);

        var distribucion = pastillero.ObtenerDistribucion();
        Assert.Equal(AcomodoPastillero.Secuencial, distribucion.Acomodo);
        Assert.Equal(2, distribucion.LugaresLibres);
        Assert.Equal((0, 0), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Manana));
        Assert.Equal((0, 1), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Noche));
        Assert.Equal((3, 1), PosicionDe(pastillero, DayOfWeek.Sunday, ParteDelDia.Noche));
    }

    [Fact]
    public void Personalizar_SinCapacidad_RechazaSinCambiarLaDistribucion()
    {
        var pastillero = Semanal(ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 2, 6));

        Assert.Equal(TipoDistribucionPastillero.Generada, pastillero.TipoDistribucion);
        Assert.Null(pastillero.FilasPersonalizadas);
        Assert.Null(pastillero.ColumnasPersonalizadas);
    }

    [Fact]
    public void Personalizar_CuadradaConLadosDistintos_Rechaza()
    {
        var pastillero = Diario(ParteDelDia.Manana);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.PersonalizarDistribucion(FormaPastillero.Cuadrada, 2, 3));
    }

    [Fact]
    public void Personalizar_ConMedicamentos_SePermitePorqueNoCambiaElTratamiento()
    {
        var pastillero = Diario(ParteDelDia.Manana);
        pastillero.AgregarMedicamento(null, ParteDelDia.Manana, Medicamento(pastillero.PerfilId));

        pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 1, 2);

        Assert.True(pastillero.TieneMedicamentos);
        Assert.Equal(1, pastillero.ObtenerDistribucion().LugaresLibres);
    }

    [Fact]
    public void AgregarMomento_QueSuperaLaGrillaPersonalizada_RechazaSinModificar()
    {
        var pastillero = Diario(ParteDelDia.Manana);
        pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 1, 1);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.AgregarMomento(ParteDelDia.Noche, new TimeOnly(21, 0)));

        Assert.Single(pastillero.Momentos);
        Assert.Single(pastillero.Casilleros);
    }

    [Fact]
    public void CambiarModalidad_QueSuperaLaGrillaPersonalizada_RechazaSinModificar()
    {
        var pastillero = Diario(ParteDelDia.Manana);
        pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 1, 1);

        Assert.Throws<DatoInvalidoException>(() => pastillero.CambiarModalidad(ModalidadPastillero.Semanal));

        Assert.Equal(ModalidadPastillero.Diario, pastillero.Modalidad);
        Assert.Single(pastillero.Casilleros);
    }

    [Fact]
    public void UsarDistribucionGenerada_DescartaLasDimensionesPersonalizadas()
    {
        var pastillero = Diario(ParteDelDia.Manana);
        pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 2, 2);

        pastillero.UsarDistribucionGenerada();

        var distribucion = pastillero.ObtenerDistribucion();
        Assert.Equal(TipoDistribucionPastillero.Generada, distribucion.Tipo);
        Assert.Equal(FormaPastillero.Rectangular, distribucion.Forma);
        Assert.Equal(1, distribucion.Filas);
        Assert.Equal(1, distribucion.Columnas);
        Assert.Null(pastillero.FilasPersonalizadas);
        Assert.Null(pastillero.ColumnasPersonalizadas);
    }

    [Fact]
    public void Plantilla_ConservaYAplicaLaDistribucionPersonalizada()
    {
        var perfilId = Guid.NewGuid();
        var origen = Diario(perfilId, ParteDelDia.Manana, ParteDelDia.Noche);
        origen.PersonalizarDistribucion(FormaPastillero.Cuadrada, 2, 2);
        var plantilla = new PlantillaPastillero("Mi diseño", origen);
        var destino = Diario(perfilId, ParteDelDia.Manana);

        plantilla.AplicarEn(destino, []);

        var distribucion = destino.ObtenerDistribucion();
        Assert.Equal(TipoDistribucionPastillero.Personalizada, distribucion.Tipo);
        Assert.Equal(FormaPastillero.Cuadrada, distribucion.Forma);
        Assert.Equal(2, distribucion.Filas);
        Assert.Equal(2, distribucion.Columnas);
    }

    [Fact]
    public void Secuencial_SinLaNavegacionMomentoCargada_UbicaLosCasilleros()
    {
        var pastillero = Semanal(ParteDelDia.Manana, ParteDelDia.Noche);
        pastillero.PersonalizarDistribucion(FormaPastillero.Cuadrada, 4, 4);
        var esperadas = pastillero.ObtenerDistribucion().Posiciones;

        // Así queda un casillero leído por la API con AsNoTracking: tiene MomentoId pero no Momento.
        var navegacion = typeof(Casillero).GetProperty(nameof(Casillero.Momento))!;
        foreach (var casillero in pastillero.Casilleros)
            navegacion.SetValue(casillero, null);

        Assert.Equal(esperadas, pastillero.ObtenerDistribucion().Posiciones);
    }

    [Fact]
    public void MomentosLeidosDesordenados_QuedanEnElOrdenDelDia()
    {
        var pastillero = Semanal(ParteDelDia.Manana, ParteDelDia.Tarde, ParteDelDia.Noche);

        // Así puede quedar un pastillero leído por la API: EF llena la lista en el orden que trae la base
        // (por ejemplo Mañana, Noche, Tarde si la tarde se agregó después).
        var momentos = (List<Momento>)typeof(Pastillero)
            .GetField("_momentos", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(pastillero)!;
        momentos.Reverse();

        Assert.Equal((1, 0), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Tarde));
        Assert.Equal((2, 0), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Noche));

        pastillero.PersonalizarDistribucion(FormaPastillero.Rectangular, 7, 3);
        Assert.Equal((0, 1), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Tarde));
        Assert.Equal((0, 2), PosicionDe(pastillero, DayOfWeek.Monday, ParteDelDia.Noche));
    }

    private static (int Fila, int Columna) PosicionDe(
        Pastillero pastillero, DayOfWeek? dia, ParteDelDia parte)
    {
        var casillero = pastillero.Casilleros.Single(c => c.Dia == dia && c.Momento.Parte == parte);
        var posicion = pastillero.ObtenerDistribucion().Posiciones.Single(p => p.CasilleroId == casillero.Id);
        return (posicion.Fila, posicion.Columna);
    }

    private static Pastillero Semanal(params ParteDelDia[] partes) =>
        Nuevo(Guid.NewGuid(), ModalidadPastillero.Semanal, partes);

    private static Pastillero Diario(params ParteDelDia[] partes) =>
        Diario(Guid.NewGuid(), partes);

    private static Pastillero Diario(Guid perfilId, params ParteDelDia[] partes) =>
        Nuevo(perfilId, ModalidadPastillero.Diario, partes);

    private static Pastillero Nuevo(Guid perfilId, ModalidadPastillero modalidad, params ParteDelDia[] partes) =>
        new(perfilId, "Prueba", DisenoPastillero.RectangularIconos, modalidad,
            partes.ToDictionary(parte => parte, Hora));

    private static TimeOnly Hora(ParteDelDia parte) => parte switch
    {
        ParteDelDia.Manana => new TimeOnly(8, 0),
        ParteDelDia.Mediodia => new TimeOnly(13, 0),
        ParteDelDia.Tarde => new TimeOnly(18, 0),
        _ => new TimeOnly(21, 0)
    };

    private static Medicamento Medicamento(Guid perfilId) => new(
        perfilId, TipoMedicamento.Pastilla, "Prueba", "1 unidad", "#AABBCC", FormaMedicamento.Redonda,
        null, null, [DayOfWeek.Monday], new DateOnly(2026, 1, 1), null, 10, 2, "");
}
