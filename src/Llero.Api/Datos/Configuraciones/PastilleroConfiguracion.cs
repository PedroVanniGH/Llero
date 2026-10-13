using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class PastilleroConfiguracion : IEntityTypeConfiguration<Pastillero>
{
    public void Configure(EntityTypeBuilder<Pastillero> builder)
    {
        builder.ToTable("Pastilleros");

        builder.HasKey(pastillero => pastillero.Id);

        builder.Property(pastillero => pastillero.Id)
            .ValueGeneratedNever();

        builder.Property(pastillero => pastillero.Nombre)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(pastillero => pastillero.Diseno)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(pastillero => pastillero.Modalidad)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.HasMany(pastillero => pastillero.Momentos)
            .WithOne()
            .HasForeignKey(momento => momento.PastilleroId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(pastillero => pastillero.Momentos)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(pastillero => pastillero.Casilleros)
            .WithOne()
            .HasForeignKey(casillero => casillero.PastilleroId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(pastillero => pastillero.Casilleros)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(pastillero => pastillero.TieneMedicamentos);
    }
}
