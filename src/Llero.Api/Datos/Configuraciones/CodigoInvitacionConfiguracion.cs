using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Llero.Api.Datos.Configuraciones;

/// <summary>
/// La tabla solo guarda códigos vigentes: la API borra el código al aceptarlo (el vínculo ya guarda
/// la fecha) y borra los vencidos del perfil al generar uno nuevo. Así queda siempre chica.
/// </summary>
public class CodigoInvitacionConfiguracion : IEntityTypeConfiguration<CodigoInvitacion>
{
    public void Configure(EntityTypeBuilder<CodigoInvitacion> builder)
    {
        builder.ToTable("CodigosInvitacion");

        builder.HasKey(codigo => codigo.Id);

        builder.Property(codigo => codigo.Id)
            .ValueGeneratedNever();

        builder.Property(codigo => codigo.Texto)
            .HasMaxLength(CodigoInvitacion.Largo)
            .IsFixedLength()
            .IsRequired();

        builder.Property(codigo => codigo.Tipo)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(codigo => codigo.FechaHoraCreacion)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(codigo => codigo.FechaHoraUso)
            .HasColumnType("timestamp with time zone");

        // Se calculan a partir de otras columnas: no se guardan.
        builder.Ignore(codigo => codigo.FechaHoraVencimiento);
        builder.Ignore(codigo => codigo.FueUsado);

        builder.HasOne<Perfil>()
            .WithMany()
            .HasForeignKey(codigo => codigo.PerfilId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Al aceptar, la API busca el código por su texto: único y con índice para que sea rápido.
        builder.HasIndex(codigo => codigo.Texto)
            .IsUnique();

        builder.HasIndex(codigo => codigo.PerfilId);
    }
}
