using Llero.Api.Datos;
using Llero.Api.Errores;
using Llero.Api.Servicios;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Los valores sensibles (cadena de conexión y clave JWT) vienen de User Secrets en desarrollo
// y de la configuración de Azure App Service en producción. Nunca de appsettings.json.
var configuracion = builder.Configuration;

// EF Core con PostgreSQL (Neon). Las migraciones NO se aplican al arrancar:
// cada desarrollador corre "dotnet ef database update".
builder.Services.AddDbContext<ContextoAplicacion>(opciones =>
    opciones.UseNpgsql(configuracion.GetConnectionString("BaseDeDatos")));

// AddIdentityCore (y no AddIdentity) para no registrar la autenticación por cookies:
// esta API solo usa JWT.
builder.Services
    .AddIdentityCore<UsuarioAplicacion>(opciones =>
    {
        opciones.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ContextoAplicacion>()
    .AddSignInManager();

// Singleton: no guarda estado entre requests, solo lee la configuración una vez.
builder.Services.AddSingleton<ServicioToken>();

// Scoped: usa el ContextoAplicacion, que vive lo que dura un request.
builder.Services.AddScoped<GeneradorDeTomas>();
builder.Services.AddScoped<ActualizadorTratamientos>();
builder.Services.AddScoped<ReacomodadorDeTomas>();
builder.Services.AddScoped<RevisorDeTomas>();

// Se crea acá (y no dentro del lambda, que se ejecuta recién en el primer request)
// para que, si falta "Jwt:Clave", la API no llegue a arrancar y el error se vea enseguida.
var claveFirma = ServicioToken.CrearClaveFirma(configuracion);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuracion["Jwt:Emisor"],
            ValidateAudience = true,
            ValidAudience = configuracion["Jwt:Audiencia"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = claveFirma
        };
    });

builder.Services.AddAuthorization();
// Los enums viajan como texto ("Cuidador", "Lectura") y no como números: la App y quien lea las
// respuestas los entienden sin conocer el orden interno del enum.
builder.Services.AddControllers()
    .AddJsonOptions(opciones => opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Los errores salen siempre con el mismo formato (ProblemDetails), y las excepciones del dominio
// se traducen a 400/403/409 en un solo lugar.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorDeExcepcionesDeDominio>();
builder.Services.AddOpenApi();

var app = builder.Build();

// Va primero: así atrapa las excepciones de todo lo que viene después (controladores incluidos).
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// El orden importa: primero se identifica al usuario (token) y después se verifican permisos.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
