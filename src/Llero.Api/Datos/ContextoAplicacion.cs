using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Datos;

/// <summary>
/// Contexto de EF Core de la API. Hereda de IdentityDbContext, que ya define las tablas
/// de usuarios, roles, claims y logins de Identity. La cadena de conexión no se escribe acá:
/// se lee de IConfiguration ("ConnectionStrings:BaseDeDatos") al registrarlo en Program.cs.
/// Los DbSet de medicamentos, tomas, pastilleros y vínculos se agregan en tareas posteriores.
/// </summary>
public class ContextoAplicacion : IdentityDbContext<UsuarioAplicacion>
{
    public ContextoAplicacion(DbContextOptions<ContextoAplicacion> opciones) : base(opciones)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Primero la configuración de Identity; sin esta llamada sus tablas quedan mal mapeadas.
        base.OnModelCreating(builder);

        builder.Entity<UsuarioAplicacion>(usuario =>
        {
            usuario.Property(u => u.NombreCompleto)
                .HasMaxLength(200)
                .IsRequired();
        });
    }
}
