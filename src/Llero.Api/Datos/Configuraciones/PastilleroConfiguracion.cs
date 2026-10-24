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

        builder.Property(pastillero => pastillero.PerfilId)
            .IsRequired();

        builder.HasOne<Perfil>()
            .WithMany()
            .HasForeignKey(pastillero => pastillero.PerfilId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // v1: un pastillero por perfil. Para permitir varios alcanza con quitar IsUnique (y resolver
        // las tomas duplicadas del mismo medicamento en dos pastilleros).
        builder.HasIndex(pastillero => pastillero.PerfilId)
            .IsUnique();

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

        builder.Property(pastillero => pastillero.TipoDistribucion)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TipoDistribucionPastillero.Generada)
            .IsRequired();

        builder.Property(pastillero => pastillero.Forma)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(FormaPastillero.Rectangular)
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
