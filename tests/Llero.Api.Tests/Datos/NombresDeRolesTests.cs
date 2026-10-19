using Llero.Api.Datos;
using Llero.Dominio.Entidades;

namespace Llero.Api.Tests.Datos;

public class NombresDeRolesTests
{
    [Fact]
    public void TiposHabilitados_SoloPaciente_NoHabilitaNingunVinculo()
    {
        var tipos = NombresDeRoles.TiposHabilitados([NombresDeRoles.Paciente]);

        Assert.Empty(tipos);
    }

    [Fact]
    public void TiposHabilitados_PacienteYCuidador_HabilitaCuidador()
    {
        var tipos = NombresDeRoles.TiposHabilitados([NombresDeRoles.Paciente, NombresDeRoles.Cuidador]);

        Assert.Equal([TipoVinculo.Cuidador], tipos);
    }

    [Fact]
    public void TiposHabilitados_TodosLosRoles_HabilitaLosDos()
    {
        var tipos = NombresDeRoles.TiposHabilitados(
            [NombresDeRoles.Paciente, NombresDeRoles.Cuidador, NombresDeRoles.Profesional]);

        Assert.Equal([TipoVinculo.Cuidador, TipoVinculo.Profesional], tipos);
    }

    [Theory]
    [InlineData(TipoVinculo.Cuidador, NombresDeRoles.Cuidador)]
    [InlineData(TipoVinculo.Profesional, NombresDeRoles.Profesional)]
    public void DeTipo_DevuelveElRolConElMismoNombre(TipoVinculo tipo, string rolEsperado)
    {
        Assert.Equal(rolEsperado, NombresDeRoles.DeTipo(tipo));
    }
}
