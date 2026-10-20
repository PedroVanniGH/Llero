using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class PlantillaPastilleroTests
{
    [Fact]
    public void GuardarYAplicar_CopiaConfiguracionYReferenciasSinTocarStockNiIdentidadDestino()
    {
        var perfil = Guid.NewGuid();
        var med = Medicamento(perfil);
        var origen = Pastillero(perfil);
        origen.AgregarMedicamento(null, ParteDelDia.Manana, med);
        var plantilla = new PlantillaPastillero("Semana", origen);
        origen.CambiarHora(ParteDelDia.Manana, new TimeOnly(11, 0));
        var destino = Pastillero(perfil);
        var id = destino.Id;

        plantilla.AplicarEn(destino, [med]);

        Assert.Equal(id, destino.Id);
        Assert.Equal(new TimeOnly(8, 0), Assert.Single(destino.Momentos).HoraConfigurada);
        Assert.Equal(id, destino.Momentos[0].PastilleroId);
        Assert.Same(med, Assert.Single(Assert.Single(destino.Casilleros).Medicamentos));
        Assert.Equal(10, med.Stock);
    }

    [Fact]
    public void Aplicar_DestinoConContenido_RechazaSinCambiarlo()
    {
        var perfil = Guid.NewGuid();
        var med = Medicamento(perfil);
        var destino = Pastillero(perfil);
        destino.AgregarMedicamento(null, ParteDelDia.Manana, med);
        var plantilla = new PlantillaPastillero("Prueba", Pastillero(perfil));

        Assert.Throws<PastilleroConMedicamentosException>(() => plantilla.AplicarEn(destino, [med]));
        Assert.Same(med, Assert.Single(destino.Casilleros[0].Medicamentos));
    }

    [Fact]
    public void Aplicar_MedicamentoDeBaja_NoDejaCambiosParciales()
    {
        var perfil = Guid.NewGuid();
        var med = Medicamento(perfil);
        var origen = Pastillero(perfil);
        origen.AgregarMedicamento(null, ParteDelDia.Manana, med);
        var plantilla = new PlantillaPastillero("Prueba", origen);
        med.DarDeBaja();
        var destino = Pastillero(perfil);
        var momentoOriginal = destino.Momentos[0].Id;

        Assert.Throws<MedicamentoDeBajaException>(() => plantilla.AplicarEn(destino, [med]));
        Assert.Equal(momentoOriginal, destino.Momentos[0].Id);
        Assert.False(destino.TieneMedicamentos);
    }

    [Fact]
    public void Aplicar_PerfilAjeno_Rechaza()
    {
        var plantilla = new PlantillaPastillero("Prueba", Pastillero(Guid.NewGuid()));
        Assert.Throws<DatoInvalidoException>(() => plantilla.AplicarEn(Pastillero(Guid.NewGuid()), []));
    }

    [Fact]
    public void Aplicar_MedicamentoFaltante_Rechaza()
    {
        var perfil = Guid.NewGuid();
        var origen = Pastillero(perfil);
        origen.AgregarMedicamento(null, ParteDelDia.Manana, Medicamento(perfil));
        var plantilla = new PlantillaPastillero("Prueba", origen);
        Assert.Throws<DatoInvalidoException>(() => plantilla.AplicarEn(Pastillero(perfil), []));
    }

    private static Pastillero Pastillero(Guid perfil) => new(perfil, "Prueba", DisenoPastillero.Tiras,
        ModalidadPastillero.Diario, new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new(8, 0) });
    private static Medicamento Medicamento(Guid perfil) => new(perfil, TipoMedicamento.Pastilla, "Prueba", "Dosis", "#AABBCC",
        FormaMedicamento.Redonda, null, null, [DayOfWeek.Monday], new DateOnly(2026, 1, 1), null, 10, 2, "");
}
