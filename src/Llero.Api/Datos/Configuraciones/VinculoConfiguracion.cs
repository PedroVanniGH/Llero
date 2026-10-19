using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class VinculoConfiguracion : IEntityTypeConfiguration<Vinculo>
{
    public void Configure(EntityTypeBuilder<Vinculo> builder)
    {
        builder.ToTable("Vinculos");

        builder.HasKey(vinculo => vinculo.Id);

        builder.Property(vinculo => vinculo.Id)
            .ValueGeneratedNever();

        builder.Property(vinculo => vinculo.UsuarioId)
            .IsRequired();

        builder.Property(vinculo => vinculo.Tipo)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(vinculo => vinculo.FechaHoraCreacion)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // La cuenta vinculada (cuidador o profesional). Si se borra la cuenta, se borran sus vínculos.
        builder.HasOne<UsuarioAplicacion>()
            .WithMany()
            .HasForeignKey(vinculo => vinculo.UsuarioId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Una persona tiene un solo vínculo por perfil: la base lo garantiza además del dominio.
        builder.HasIndex(vinculo => new { vinculo.PerfilId, vinculo.UsuarioId })
            .IsUnique();

        // Para buscar rápido a qué perfiles está vinculada una cuenta ("mis perfiles" y quitar un rol).
        builder.HasIndex(vinculo => vinculo.UsuarioId);
    }
}
