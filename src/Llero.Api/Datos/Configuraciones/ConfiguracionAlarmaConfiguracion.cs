using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class ConfiguracionAlarmaConfiguracion : IEntityTypeConfiguration<ConfiguracionAlarma>
{
    public void Configure(EntityTypeBuilder<ConfiguracionAlarma> builder)
    {
        builder.ToTable("ConfiguracionesAlarma");

        builder.HasKey(configuracion => configuracion.Id);

        builder.Property(configuracion => configuracion.Id)
            .ValueGeneratedNever();

        builder.Property(configuracion => configuracion.UsuarioId)
            .IsRequired();

        // Una configuración por usuario; si se borra la cuenta, se borra su configuración.
        builder.HasOne<UsuarioAplicacion>()
            .WithOne()
            .HasForeignKey<ConfiguracionAlarma>(configuracion => configuracion.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(configuracion => configuracion.UsuarioId)
            .IsUnique();
    }
}
