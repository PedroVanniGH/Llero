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
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(toma => toma.Estado)
            .IsConcurrencyToken()
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(toma => toma.FechaHoraRespuesta)
            .HasColumnType("timestamp with time zone");

        builder.Property(toma => toma.FechaHoraReal)
            .HasColumnType("timestamp with time zone");

        // Se calcula a partir de FechaHoraReal y FechaHoraProgramada: no es una columna.
        builder.Ignore(toma => toma.HoraDeReferencia);

        builder.HasOne(toma => toma.Medicamento)
            .WithMany()
            .HasForeignKey(toma => toma.MedicamentoId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(toma => toma.ParteDelDia)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // Identidad natural de la toma: generar dos veces la misma jornada no la duplica.
        builder.HasIndex(toma => new { toma.MedicamentoId, toma.Jornada, toma.ParteDelDia, toma.NumeroDeToma })
            .IsUnique();
    }
}
