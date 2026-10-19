using Llero.Dominio.Entidades;

namespace Llero.Dominio.Tests;

public class MomentoTests
{
    [Fact]
    public void Constructor_AsignaUnaIdentidadPersistente()
    {
        var horas = new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new TimeOnly(8, 0) };
        var pastillero = new Pastillero(Guid.NewGuid(), "Mi pastillero", DisenoPastillero.RectangularIconos, ModalidadPastillero.Semanal, horas);

        var momento = pastillero.Momentos[0];

        Assert.NotEqual(Guid.Empty, momento.Id);
        Assert.Equal(pastillero.Id, momento.PastilleroId);
    }
}
