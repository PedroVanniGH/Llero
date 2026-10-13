using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class TomaConfiguracion : IEntityTypeConfiguration<Toma>
{
    public void Configure(EntityTypeBuilder<Toma> builder)
    {
        builder.ToTable("Tomas", tabla =>
        {
            tabla.HasCheckConstraint(
                "CK_Tomas_VecesQueVolvioASonar",
                "\"VecesQueVolvioASonar\" >= 0");
        });

        builder.HasKey(toma => toma.Id);

        builder.Property(toma => toma.Id)
            .ValueGeneratedNever();

        builder.Property(toma => toma.MedicamentoId)
            .IsRequired();

        builder.Property(toma => toma.FechaHoraProgramada)
            .HasColumnType("timestamp without time zone")
            .IsRequired();

        builder.Property(toma => toma.Estado)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(toma => toma.FechaHoraRespuesta)
            .HasColumnType("timestamp without time zone");

        builder.HasOne(toma => toma.Medicamento)
            .WithMany()
            .HasForeignKey(toma => toma.MedicamentoId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(toma => new { toma.MedicamentoId, toma.FechaHoraProgramada });
    }
}
