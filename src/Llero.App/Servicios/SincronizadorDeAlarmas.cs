using Llero.App.Modelos;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;

namespace Llero.App.Servicios;

/// <summary>
/// Mantiene las alarmas del teléfono al día: descarga las tomas de los próximos días de los perfiles que
/// administra la cuenta (no los que cuida: esas alarmas suenan en el teléfono del paciente), las guarda,
/// calcula las alarmas con <see cref="AgendaDeAlarmas"/> y las programa. También responde desde la notificación.
/// Las alarmas nunca dependen del servidor: si no hay red, se programan con lo último guardado.
/// </summary>
public class SincronizadorDeAlarmas : IActualizadorAlarmasMedicamentos, IActualizadorAlarmasPastilleros
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly IServicioPerfiles _perfiles;
    private readonly IServicioTomas _tomas;
    private readonly IServicioConfiguracionAlarmas _configuracion;
    private readonly ColaDeRespuestas _cola;
    private readonly AlmacenDeTomas _almacen;
    private readonly IProgramadorDeAlarmas _programador;

    // Una sola sincronización a la vez: la pueden disparar abrir la App, volver la red y responder una alarma.
    private readonly SemaphoreSlim _candado = new(1, 1);

    public SincronizadorDeAlarmas(
        IServicioAutenticacion autenticacion,
        IServicioPerfiles perfiles,
        IServicioTomas tomas,
        IServicioConfiguracionAlarmas configuracion,
        ColaDeRespuestas cola,
        AlmacenDeTomas almacen,
        IProgramadorDeAlarmas programador)
    {
        _autenticacion = autenticacion;
        _perfiles = perfiles;
        _tomas = tomas;
        _configuracion = configuracion;
        _cola = cola;
        _almacen = almacen;
        _programador = programador;

        // Cuando la API acepta una respuesta (o la reacomoda), las horas pueden haber cambiado: se descarga de nuevo.
        _tomas.TomasCambiaron += AlCambiarLasTomas;
    }

    /// <summary>
    /// Manda la cola, descarga las tomas de hoy y los dos días siguientes y reprograma las alarmas.
    /// Sin conexión, reprograma con lo guardado. No lanza excepciones por falta de red.
    /// </summary>
    public async Task SincronizarAsync()
    {
        if (!await AsegurarSesionAsync())
            return;

        // Si la API aceptó respuestas de la cola, TomasCambiaron ya disparó otra sincronización: no se repite.
        if (await _tomas.EnviarPendientesAsync() > 0)
            return;

        await _candado.WaitAsync();
        try
        {
            await DescargarAsync();
            await ReprogramarAsync();
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>
    /// Vuelve a programar las alarmas con lo guardado, sin internet. Lo usa el reinicio del celular:
    /// Android borra todas las alarmas al apagarse.
    /// </summary>
    public async Task ReprogramarDesdeLoGuardadoAsync()
    {
        await _candado.WaitAsync();
        try
        {
            await ReprogramarAsync();
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>
    /// Responde todas las tomas de una alarma desde la notificación ("Tomé todas", "No la tomé", "Ahora la tomo").
    /// Primero guarda cada respuesta en la cola: si Android cierra la App en medio del envío, no se pierde.
    /// Después actualiza el teléfono, reprograma (para que no vuelva a sonar) y recién ahí intenta mandar.
    /// Cada toma se manda por separado: si la API rechaza una (por ejemplo, sin stock), las demás se registran igual.
    /// </summary>
    public async Task ResponderDesdeAlarmaAsync(IReadOnlyList<Guid> tomaIds, EstadoToma estado)
    {
        await AsegurarSesionAsync();
        var ahora = DateTimeOffset.Now;

        await _candado.WaitAsync();
        try
        {
            var guardadas = await _almacen.LeerAsync();
            var respuestas = new List<RespuestaPendiente>();

            foreach (var guardada in guardadas.Where(g => tomaIds.Contains(g.Toma.Id) && g.Toma.EsperaRespuesta))
            {
                // Después de posponer el máximo de veces, solo se puede responder Tomada o No tomada.
                if (estado == EstadoToma.Pospuesta && guardada.Toma.VecesQueVolvioASonar >= ReglasConfirmacionToma.MaximoPostergaciones)
                    continue;

                var respuesta = RespuestaPendiente.ParaResponder(guardada.PerfilId, guardada.Toma.Id, estado, ahora);
                await _cola.AgregarAsync(respuesta);
                respuestas.Add(respuesta);
            }

            await _almacen.AplicarAsync(respuestas);
            await ReprogramarAsync();
        }
        finally
        {
            _candado.Release();
        }

        // Si hay red, la API las recibe ahora y TomasCambiaron dispara una sincronización completa.
        await _tomas.EnviarPendientesAsync();
    }

    /// <summary>Después de una baja confirmada, retira sus tomas locales sin depender de descargarlas de nuevo.</summary>
    public async Task RetirarMedicamentoAsync(Guid perfilId, Guid medicamentoId)
    {
        await _candado.WaitAsync();
        try
        {
            var guardadas = await _almacen.LeerAsync();
            var restantes = guardadas.Where(g => g.PerfilId != perfilId || g.Toma.MedicamentoId != medicamentoId);
            await _almacen.ReemplazarAsync(restantes, await _cola.ObtenerPendientesAsync());
            // También quita notificaciones que ya estén sonando; luego reconstruye la agenda restante.
            _programador.CancelarTodas();
            await ReprogramarAsync();
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>Retira la agenda del perfil borrado y recompone la de los demás perfiles.</summary>
    public async Task RetirarPastilleroAsync(Guid perfilId)
    {
        await _candado.WaitAsync();
        try
        {
            var guardadas = await _almacen.LeerAsync();
            await _almacen.ReemplazarAsync(guardadas.Where(g => g.PerfilId != perfilId),
                await _cola.ObtenerPendientesAsync());
            _programador.CancelarTodas();
            await ReprogramarAsync();
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>Quita la agenda vieja antes de descargar la nueva; sin red no vuelve a programar datos obsoletos.</summary>
    public async Task ActualizarTratamientoAsync(Guid perfilId)
    {
        await RetirarPastilleroAsync(perfilId);
        await SincronizarAsync();
    }

    /// <summary>Al cerrar sesión: cancela las alarmas y borra las tomas y la cola de la cuenta anterior.</summary>
    public async Task DetenerAsync()
    {
        await _candado.WaitAsync();
        try
        {
            _programador.CancelarTodas();
            _almacen.Borrar();
            await _cola.VaciarAsync();
        }
        finally
        {
            _candado.Release();
        }
    }

    // Si Android abrió la App solo para atender una alarma o el reinicio, la sesión todavía no se leyó.
    private async Task<bool> AsegurarSesionAsync()
    {
        if (_autenticacion.SesionActual is null)
            await _autenticacion.RecuperarSesionAsync();

        return _autenticacion.SesionActual is { EstaVencida: false };
    }

    private async Task DescargarAsync()
    {
        try
        {
            var perfiles = await _perfiles.ObtenerMisPerfilesAsync();
            var descargadas = new List<TomaDelPerfil>();

            // Solo los perfiles que administra (el propio y los a cargo): suenan en este teléfono.
            foreach (var perfil in perfiles.Where(p => p.Acceso == NivelDeAcceso.Total))
            {
                var tomas = await _tomas.ListarAsync(perfil.Id);
                descargadas.AddRange(tomas.Select(t => new TomaDelPerfil(perfil.Id, t)));
            }

            await _almacen.ReemplazarAsync(descargadas, await _cola.ObtenerPendientesAsync());
        }
        catch (ErrorDeApiException)
        {
            // Sin red o con la API caída se sigue con lo guardado: las alarmas no dependen del servidor.
            // Las respuestas que quedaron en la cola se aplican igual, para que esas tomas no vuelvan a sonar.
            await _almacen.AplicarAsync(await _cola.ObtenerPendientesAsync());
        }
    }

    private async Task ReprogramarAsync()
    {
        var configuracionInfo = await _configuracion.ObtenerAsync();
        var configuracion = configuracionInfo.ADominio(_autenticacion.SesionActual?.Email ?? "telefono");
        var guardadas = await _almacen.LeerAsync();

        var tomasParaAlarma = guardadas.Select(g => new TomaParaAlarma(
            g.Toma.Id,
            EnUtc(g.Toma.FechaHoraProgramada),
            g.Toma.Estado,
            g.Toma.FechaHoraRespuesta is { } respuesta ? EnUtc(respuesta) : null));

        var agenda = AgendaDeAlarmas.Planificar(tomasParaAlarma, configuracion, DateTime.UtcNow);
        var porId = guardadas.ToDictionary(g => g.Toma.Id, g => g.Toma);

        var alarmas = agenda
            .Select(a => CrearAlarmaLocal(a, porId, configuracionInfo.MinutosQueSuena))
            .ToList();

        _programador.Programar(alarmas);
    }

    private static AlarmaLocal CrearAlarmaLocal(AlarmaProgramada alarma, Dictionary<Guid, TomaInfo> porId, int minutosQueSuena)
    {
        var tomas = alarma.TomaIds.Select(id => porId[id]).ToList();

        var titulo = alarma.NumeroDeSonido == 1 ? "Es hora de tu medicación" : "Recordatorio: no respondiste la alarma";
        var texto = string.Join(" · ", tomas.Select(TextosDeToma.Medicamento));
        bool puedePosponer = tomas.All(t => t.VecesQueVolvioASonar < ReglasConfirmacionToma.MaximoPostergaciones);

        return new AlarmaLocal(alarma.Hora, alarma.NumeroDeSonido, alarma.TomaIds, titulo, texto, puedePosponer, minutosQueSuena);
    }

    // Las fechas de la API son UTC; al leerlas del JSON se marca el tipo para que las cuentas no las corran.
    private static DateTime EnUtc(DateTime fecha) => DateTime.SpecifyKind(fecha, DateTimeKind.Utc);

    // async void solo en manejadores de eventos; atrapa todo porque una excepción acá cerraría la App.
    private async void AlCambiarLasTomas(object? sender, EventArgs e)
    {
        try
        {
            await SincronizarAsync();
        }
        catch (Exception)
        {
            // Se vuelve a intentar al abrir la App o al volver la red.
        }
    }
}
