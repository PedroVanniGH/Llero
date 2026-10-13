using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class MomentoConfiguracion : IEntityTypeConfiguration<Momento>
{
    public void Configure(EntityTypeBuilder<Momento> builder)
    {
        builder.ToTable("Momentos");

        builder.HasKey(momento => momento.Id);

        builder.Property(momento => momento.Id)
            .ValueGeneratedNever();

        builder.Property(momento => momento.PastilleroId)
            .IsRequired();

        builder.Property(momento => momento.Identificador)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(momento => momento.HoraConfigurada)
            .HasColumnType("time without time zone")
            .IsRequired();

        builder.HasIndex(momento => new { momento.PastilleroId, momento.Identificador })
            .IsUnique();
    }
}
