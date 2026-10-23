using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

/// <summary>
/// Las recetas nunca se borran (se anulan): quedan como historial de lo que indicó cada profesional.
/// Las indicaciones son parte de la receta (OwnsMany): se guardan y se cargan siempre con ella y no tienen DbSet propio.
/// </summary>
public class RecetaConfiguracion : IEntityTypeConfiguration<Receta>
{
    public void Configure(EntityTypeBuilder<Receta> builder)
    {
        builder.ToTable("Recetas");

        builder.HasKey(receta => receta.Id);

        builder.Property(receta => receta.Id)
            .ValueGeneratedNever();

        builder.Property(receta => receta.ProfesionalUsuarioId)
            .IsRequired();

        builder.Property(receta => receta.Observaciones)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(receta => receta.FechaHoraEmision)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(receta => receta.FechaHoraAplicacion)
            .HasColumnType("timestamp with time zone");

        builder.Property(receta => receta.FechaHoraAnulacion)
            .HasColumnType("timestamp with time zone");

        // Se calculan a partir de las fechas: no se guardan.
        builder.Ignore(receta => receta.EstaAplicada);
        builder.Ignore(receta => receta.EstaAnulada);

        builder.HasOne<Perfil>()
            .WithMany()
            .HasForeignKey(receta => receta.PerfilId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Quién la emitió. NoAction: la receta es historial y no tiene que desaparecer si cambia algo de la cuenta.
        builder.HasOne<UsuarioAplicacion>()
            .WithMany()
            .HasForeignKey(receta => receta.ProfesionalUsuarioId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(receta => receta.PerfilId);
        builder.HasIndex(receta => receta.ProfesionalUsuarioId);

        builder.OwnsMany(receta => receta.Indicaciones, indicacion =>
        {
            indicacion.ToTable("IndicacionesDeReceta");
            indicacion.WithOwner().HasForeignKey("RecetaId");

            indicacion.HasKey(i => i.Id);
            indicacion.Property(i => i.Id).ValueGeneratedNever();

            indicacion.Property(i => i.Tipo)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            indicacion.Property(i => i.NombreMedicamento)
                .HasMaxLength(200)
                .IsRequired();

            indicacion.Property(i => i.Dosis)
                .HasMaxLength(100)
                .IsRequired();

            indicacion.Property(i => i.Indicaciones)
                .HasMaxLength(1000)
                .IsRequired();

            indicacion.Property(i => i.FechaInicio)
                .HasColumnType("date")
                .IsRequired();

            indicacion.Property(i => i.FechaFin)
                .HasColumnType("date");

            indicacion.Ignore(i => i.EsCadaXHoras);

            // Partes y días como arreglos de texto, igual que Medicamento.DiasDeLaSemana.
            var partes = indicacion.Property(i => i.Partes)
                .HasField("_partes")
                .UsePropertyAccessMode(PropertyAccessMode.Field)
                .HasConversion(
                    valores => valores.OrderBy(parte => parte).Select(parte => parte.ToString()).ToArray(),
                    textos => textos.Select(texto => Enum.Parse<ParteDelDia>(texto)).ToHashSet())
                .HasColumnType("text[]")
                .IsRequired();
            partes.Metadata.SetValueComparer(ComparadorDeConjunto<ParteDelDia>());

            var dias = indicacion.Property(i => i.Dias)
                .HasField("_dias")
                .UsePropertyAccessMode(PropertyAccessMode.Field)
                .HasConversion(
                    valores => valores.OrderBy(dia => dia).Select(dia => dia.ToString()).ToArray(),
                    textos => textos.Select(texto => Enum.Parse<DayOfWeek>(texto)).ToHashSet())
                .HasColumnType("text[]")
                .IsRequired();
            dias.Metadata.SetValueComparer(ComparadorDeConjunto<DayOfWeek>());
        });

        builder.Navigation(receta => receta.Indicaciones)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    // Para que EF sepa si un conjunto cambió: compara los elementos sin importar el orden.
    private static ValueComparer<IReadOnlyCollection<T>> ComparadorDeConjunto<T>() where T : struct, Enum =>
        new(
            (izquierda, derecha) => izquierda != null
                && derecha != null
                && izquierda.OrderBy(valor => valor).SequenceEqual(derecha.OrderBy(valor => valor)),
            valores => valores.OrderBy(valor => valor).Aggregate(0, (hash, valor) => HashCode.Combine(hash, valor.GetHashCode())),
            valores => valores.ToHashSet());
}
