using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class CasilleroConfiguracion : IEntityTypeConfiguration<Casillero>
{
    public void Configure(EntityTypeBuilder<Casillero> builder)
    {
        builder.ToTable("Casilleros");

        builder.HasKey(casillero => casillero.Id);

        builder.Property(casillero => casillero.Id)
            .ValueGeneratedNever();

        builder.Property(casillero => casillero.PastilleroId)
            .IsRequired();

        builder.Property(casillero => casillero.MomentoId)
            .IsRequired();

        builder.Property(casillero => casillero.Dia)
            .HasConversion<string>()
            .HasMaxLength(10);

        builder.HasOne(casillero => casillero.Momento)
            .WithMany()
            .HasForeignKey(casillero => new { casillero.PastilleroId, casillero.MomentoId })
            .HasPrincipalKey(momento => new { momento.PastilleroId, momento.Id })
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(casillero => casillero.Medicamentos)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "CasilleroMedicamento",
                relacion => relacion
                    .HasOne<Medicamento>()
                    .WithMany()
                    .HasForeignKey("MedicamentoId")
                    .OnDelete(DeleteBehavior.Restrict),
                relacion => relacion
                    .HasOne<Casillero>()
                    .WithMany()
                    .HasForeignKey("CasilleroId")
                    .OnDelete(DeleteBehavior.Cascade),
                relacion =>
                {
                    relacion.ToTable("CasilleroMedicamentos");
                    relacion.HasKey("CasilleroId", "MedicamentoId");
                });

        builder.Navigation(casillero => casillero.Medicamentos)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
