using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

public class MedicamentoConfiguracion : IEntityTypeConfiguration<Medicamento>
{
    public void Configure(EntityTypeBuilder<Medicamento> builder)
    {
        builder.ToTable("Medicamentos", tabla =>
        {
            tabla.HasCheckConstraint("CK_Medicamentos_Stock", "\"Stock\" >= 0");
            tabla.HasCheckConstraint("CK_Medicamentos_UmbralReposicion", "\"UmbralReposicion\" >= 0");
            tabla.HasCheckConstraint(
                "CK_Medicamentos_Fechas",
                "\"FechaFin\" IS NULL OR \"FechaFin\" >= \"FechaInicio\"");
        });

        builder.HasKey(medicamento => medicamento.Id);

        builder.Property(medicamento => medicamento.Id)
            .ValueGeneratedNever();

        builder.Property(medicamento => medicamento.PerfilId)
            .IsRequired();

        builder.HasOne<Perfil>()
            .WithMany()
            .HasForeignKey(medicamento => medicamento.PerfilId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Para listar rápido los medicamentos de un perfil y verificar permisos sin pasar por los casilleros.
        builder.HasIndex(medicamento => medicamento.PerfilId);

        // La receta de la que viene (opcional). NoAction: las recetas no se borran (se anulan), y si se borra
        // un perfil entero, Postgres resuelve primero todas las cascadas y recién después verifica.
        builder.HasOne<Receta>()
            .WithMany()
            .HasForeignKey(medicamento => medicamento.RecetaId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(medicamento => medicamento.RecetaId);

        builder.Ignore(medicamento => medicamento.FueIndicadoPorProfesional);

        // EF comprueba el stock original al actualizar: un descuento y una carga simultáneos
        // no pueden sobrescribirse silenciosamente. El conflicto se devuelve como HTTP 409.
        builder.Property(medicamento => medicamento.Stock)
            .IsConcurrencyToken();

        builder.Property(medicamento => medicamento.EstaDeBaja)
            .IsConcurrencyToken();

        builder.Property(medicamento => medicamento.Tipo)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(medicamento => medicamento.Nombre)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(medicamento => medicamento.Dosis)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(medicamento => medicamento.Color)
            .HasMaxLength(7)
            .IsFixedLength()
            .IsRequired();

        builder.Property(medicamento => medicamento.Forma)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        var comparadorDias = new ValueComparer<IReadOnlyCollection<DayOfWeek>>(
            (izquierda, derecha) => izquierda != null
                && derecha != null
                && izquierda.OrderBy(dia => dia).SequenceEqual(derecha.OrderBy(dia => dia)),
            dias => dias.OrderBy(dia => dia)
                .Aggregate(0, (hash, dia) => HashCode.Combine(hash, dia.GetHashCode())),
            dias => dias.ToHashSet());

        var diasDeLaSemana = builder.Property(medicamento => medicamento.DiasDeLaSemana)
            .HasField("_diasDeLaSemana")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                dias => dias.OrderBy(dia => dia).Select(dia => dia.ToString()).ToArray(),
                valores => valores.Select(valor => Enum.Parse<DayOfWeek>(valor)).ToHashSet())
            .HasColumnType("text[]")
            .IsRequired();

        diasDeLaSemana.Metadata.SetValueComparer(comparadorDias);

        builder.Property(medicamento => medicamento.FechaInicio)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(medicamento => medicamento.FechaFin)
            .HasColumnType("date");

        builder.Property(medicamento => medicamento.Indicaciones)
            .HasMaxLength(1000)
            .IsRequired();
    }
}
