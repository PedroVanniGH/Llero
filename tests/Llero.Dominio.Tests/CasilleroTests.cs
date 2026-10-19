using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class CasilleroTests
{
    // Los momentos solo los crea el pastillero, así que el casillero se toma de uno.
    private static Momento CrearMomento()
    {
        var horas = new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new TimeOnly(8, 0) };
        var pastillero = new Pastillero(Guid.NewGuid(), "Mi pastillero", DisenoPastillero.RectangularIconos, ModalidadPastillero.Semanal, horas);
        return pastillero.Momentos[0];
    }

    private static Casillero CrearCasillero()
    {
        return new Casillero(CrearMomento(), DayOfWeek.Monday);
    }

    private static Medicamento CrearMedicamento(string nombre = "Ibuprofeno")
    {
        return new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Pastilla,
            nombre,
            "400 mg",
            "#FF8800",
            FormaMedicamento.Redonda,
            intervaloHoras: null,
            tomasPorJornada: null,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock: 10,
            umbralReposicion: 3,
            "Tomar con comida");
    }

    [Fact]
    public void Constructor_AsignaIdentidadYClavesDelMomento()
    {
        var momento = CrearMomento();

        var casillero = new Casillero(momento, DayOfWeek.Monday);

        Assert.NotEqual(Guid.Empty, casillero.Id);
        Assert.Equal(momento.Id, casillero.MomentoId);
        Assert.Equal(momento.PastilleroId, casillero.PastilleroId);
    }

    [Fact]
    public void AgregarMedicamento_Repetido_LanzaExcepcion()
    {
        var casillero = CrearCasillero();
        var medicamento = CrearMedicamento();
        casillero.AgregarMedicamento(medicamento);

        Assert.Throws<DatoInvalidoException>(() => casillero.AgregarMedicamento(medicamento));
        Assert.Single(casillero.Medicamentos);
    }

    [Fact]
    public void QuitarMedicamento_QueEsta_LoSaca()
    {
        var casillero = CrearCasillero();
        var ibuprofeno = CrearMedicamento();
        var paracetamol = CrearMedicamento("Paracetamol");
        casillero.AgregarMedicamento(ibuprofeno);
        casillero.AgregarMedicamento(paracetamol);

        casillero.QuitarMedicamento(ibuprofeno);

        Assert.Equal(new[] { paracetamol }, casillero.Medicamentos);
    }

    [Fact]
    public void QuitarMedicamento_QueNoEsta_LanzaExcepcion()
    {
        var casillero = CrearCasillero();
        casillero.AgregarMedicamento(CrearMedicamento());

        Assert.Throws<DatoInvalidoException>(() => casillero.QuitarMedicamento(CrearMedicamento("Paracetamol")));
        Assert.Single(casillero.Medicamentos);
    }

    [Fact]
    public void QuitarMedicamento_Nulo_LanzaExcepcion()
    {
        var casillero = CrearCasillero();

        Assert.Throws<DatoInvalidoException>(() => casillero.QuitarMedicamento(null!));
    }
}
