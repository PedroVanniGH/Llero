using Llero.Dominio.Entidades;

namespace Llero.Dominio.Tests;

public class MomentoTests
{
    [Fact]
    public void Constructor_AsignaUnaIdentidadPersistente()
    {
        var momento = new Momento(MomentoDia.Manana, new TimeOnly(8, 0));

        Assert.NotEqual(Guid.Empty, momento.Id);
    }
}
