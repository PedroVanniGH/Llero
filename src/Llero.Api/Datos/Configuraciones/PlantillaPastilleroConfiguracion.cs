using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class PlantillaPastilleroConfiguracion : IEntityTypeConfiguration<PlantillaPastillero>
{
    public void Configure(EntityTypeBuilder<PlantillaPastillero> builder)
    {
        builder.ToTable("PlantillasPastilleros");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Nombre).HasMaxLength(100).IsRequired();
        builder.HasOne<Perfil>().WithMany().HasForeignKey(p => p.PerfilId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(p => p.Diseno).HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.Modalidad).HasConversion<string>().HasMaxLength(10);
        builder.Property(p => p.TipoDistribucion).HasConversion<string>().HasMaxLength(20)
            .HasDefaultValue(TipoDistribucionPastillero.Generada);
        builder.Property(p => p.Forma).HasConversion<string>().HasMaxLength(20)
            .HasDefaultValue(FormaPastillero.Rectangular);
        builder.OwnsMany(p => p.Momentos, momentos =>
        {
            momentos.ToTable("MomentosPlantilla");
            momentos.WithOwner().HasForeignKey("PlantillaId");
            momentos.HasKey(m => m.Id);
            momentos.Property(m => m.Id).ValueGeneratedNever();
            momentos.Property(m => m.Parte).HasConversion<string>().HasMaxLength(20);
        });
        builder.OwnsMany(p => p.Colocaciones, colocaciones =>
        {
            colocaciones.ToTable("ColocacionesPlantilla");
            colocaciones.WithOwner().HasForeignKey("PlantillaId");
            colocaciones.HasKey(c => c.Id);
            colocaciones.Property(c => c.Id).ValueGeneratedNever();
            colocaciones.Property(c => c.Parte).HasConversion<string>().HasMaxLength(20);
            colocaciones.Property(c => c.Dia).HasConversion<string>().HasMaxLength(10);
        });
        builder.Navigation(p => p.Momentos).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(p => p.Colocaciones).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
