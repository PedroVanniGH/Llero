using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Datos;

/// <summary>
/// Contexto de EF Core de la API. Hereda de IdentityDbContext, que ya define las tablas
/// de usuarios, roles, claims y logins de Identity. La cadena de conexión no se escribe acá:
/// se lee de IConfiguration ("ConnectionStrings:BaseDeDatos") al registrarlo en Program.cs.
/// Los DbSet exponen las entidades persistentes para consultarlas y registrar cambios.
/// </summary>
public class ContextoAplicacion : IdentityDbContext<UsuarioAplicacion>
{
    public DbSet<Casillero> Casilleros => Set<Casillero>();
    public DbSet<ConfiguracionAlarma> ConfiguracionesAlarma => Set<ConfiguracionAlarma>();
    public DbSet<CodigoInvitacion> CodigosInvitacion => Set<CodigoInvitacion>();
    public DbSet<Medicamento> Medicamentos => Set<Medicamento>();
    public DbSet<Momento> Momentos => Set<Momento>();
    public DbSet<Pastillero> Pastilleros => Set<Pastillero>();
    public DbSet<PlantillaPastillero> PlantillasPastilleros => Set<PlantillaPastillero>();
    public DbSet<Perfil> Perfiles => Set<Perfil>();
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<Toma> Tomas => Set<Toma>();
    public DbSet<Vinculo> Vinculos => Set<Vinculo>();

    public ContextoAplicacion(DbContextOptions<ContextoAplicacion> opciones) : base(opciones)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Primero la configuración de Identity; sin esta llamada sus tablas quedan mal mapeadas.
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ContextoAplicacion).Assembly);
    }
}
