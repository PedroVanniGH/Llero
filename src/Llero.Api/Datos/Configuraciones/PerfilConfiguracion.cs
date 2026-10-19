using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class PerfilConfiguracion : IEntityTypeConfiguration<Perfil>
{
    public void Configure(EntityTypeBuilder<Perfil> builder)
    {
        builder.ToTable("Perfiles");

        builder.HasKey(perfil => perfil.Id);

        builder.Property(perfil => perfil.Id)
            .ValueGeneratedNever();

        builder.Property(perfil => perfil.Nombre)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(perfil => perfil.TitularUsuarioId)
            .IsRequired();

        builder.Property(perfil => perfil.EsACargo)
            .IsRequired();

        // El titular es una cuenta de Identity. El dominio solo guarda su Id (string),
        // así que la relación se declara sin propiedad de navegación.
        builder.HasOne<UsuarioAplicacion>()
            .WithMany()
            .HasForeignKey(perfil => perfil.TitularUsuarioId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Para buscar rápido todos los perfiles de una cuenta ("mis perfiles").
        // Los dos índices van con nombre: si no, EF los toma como uno solo porque son sobre la misma columna.
        builder.HasIndex(perfil => perfil.TitularUsuarioId, "IX_Perfiles_TitularUsuarioId");

        // Cada cuenta tiene un solo perfil propio: índice único solo sobre las filas que no son a cargo.
        builder.HasIndex(perfil => perfil.TitularUsuarioId, "IX_Perfiles_PerfilPropioUnico")
            .IsUnique()
            .HasFilter("\"EsACargo\" = false");

        builder.HasMany(perfil => perfil.Vinculos)
            .WithOne()
            .HasForeignKey(vinculo => vinculo.PerfilId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(perfil => perfil.Vinculos)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
