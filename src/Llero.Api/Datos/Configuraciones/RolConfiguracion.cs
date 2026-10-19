using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

/// <summary>
/// Carga los tres roles como datos iniciales de la migración (en la tabla AspNetRoles de Identity),
/// así existen en cualquier base sin código extra al arrancar la API.
/// Los Id y ConcurrencyStamp son fijos: si cambiaran, cada migración nueva intentaría reescribir los roles.
/// </summary>
public class RolConfiguracion : IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        builder.HasData(
            CrearRol("5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a01", NombresDeRoles.Paciente),
            CrearRol("5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a02", NombresDeRoles.Cuidador),
            CrearRol("5b1f0d2e-6a4c-4b8e-9f3a-1c2d3e4f5a03", NombresDeRoles.Profesional));
    }

    private static IdentityRole CrearRol(string id, string nombre)
    {
        return new IdentityRole
        {
            Id = id,
            Name = nombre,
            NormalizedName = nombre.ToUpperInvariant(),
            ConcurrencyStamp = id
        };
    }
}
