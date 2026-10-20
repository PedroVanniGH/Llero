using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;

namespace Llero.App.VistasModelo;

/// <summary>
/// Una tarjeta de la pantalla de alarma: una toma con sus botones. Cada tarjeta responde su toma por separado,
/// así si una falla (por ejemplo, sin stock) el error queda solo en ella y las demás se registran igual (diseño §7).
/// </summary>
public partial class FilaAlarma : ObservableObject
{
    private readonly IServicioTomas _tomas;
    private readonly DateTime _programadaUtc;

    public Guid PerfilId { get; }
    public Guid TomaId { get; }
    public string Nombre { get; }
    public string Dosis { get; }
    public Color ColorPastilla { get; }

    /// <summary>Hora programada en la hora del celular, por ejemplo "08:30".</summary>
    public string Hora { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoEstado), nameof(EsperaRespuesta), nameof(PuedePosponer), nameof(EstaPendiente), nameof(MuestraBotones))]
    private EstadoToma _estado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedePosponer))]
    private int _vecesQueVolvioASonar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayAviso))]
    private string _mensajeAviso = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraBotones), nameof(MuestraVolverAlHorario))]
    private bool _pideHoraReal;

    [ObservableProperty]
    private TimeSpan _horaReal;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraBotones), nameof(MuestraVolverAlHorario))]
    private bool _estaEnviando;

    // Cuántas tomas del mismo medicamento quedan sin responder hoy después de esta (solo en "cada X horas").
    private readonly int _siguientesPendientes;

    public Guid MedicamentoId { get; }

    /// <summary>El medicamento es "cada X horas": se puede reacomodar y volver al horario configurado.</summary>
    public bool EsCadaXHoras { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraVolverAlHorario))]
    private bool _ofreceReacomodar;

    [ObservableProperty]
    private string _textoReacomodar = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraVolverAlHorario))]
    private bool _pideConfirmarHorario;

    [ObservableProperty]
    private string _avisoHorario = string.Empty;

    /// <summary>Se dispara cuando la toma recibe una respuesta, para que la pantalla vea si quedan pendientes.</summary>
    public event EventHandler? Respondida;

    /// <param name="esCadaXHoras">El medicamento tiene más de una toma por jornada.</param>
    /// <param name="siguientesPendientes">Tomas del mismo medicamento que quedan sin responder hoy después de esta.</param>
    public FilaAlarma(TomaDelPerfil guardada, IServicioTomas tomas, bool esCadaXHoras, int siguientesPendientes)
    {
        _tomas = tomas;
        var toma = guardada.Toma;

        EsCadaXHoras = esCadaXHoras;
        _siguientesPendientes = siguientesPendientes;
        MedicamentoId = toma.MedicamentoId;
        PerfilId = guardada.PerfilId;
        TomaId = toma.Id;
        Nombre = toma.NombreMedicamento;
        Dosis = toma.Dosis;
        ColorPastilla = Color.TryParse(toma.Color, out var color) ? color : Colors.LightGray;
        Hora = toma.ProgramadaLocal.ToString("HH:mm");
        _programadaUtc = DateTime.SpecifyKind(toma.FechaHoraProgramada, DateTimeKind.Utc);
        _estado = toma.Estado;
        _vecesQueVolvioASonar = toma.VecesQueVolvioASonar;
    }

    /// <summary>El estado en palabras (la información nunca depende solo del color).</summary>
    public string TextoEstado => Estado == EstadoToma.Pospuesta
        ? "Pospuesta: vuelve a sonar en unos minutos"
        : TextosDeToma.Estado(Estado);

    /// <summary>Todavía se puede responder: Pendiente o Pospuesta.</summary>
    public bool EsperaRespuesta => Estado is EstadoToma.Pendiente or EstadoToma.Pospuesta;

    /// <summary>Sin ninguna respuesta. Una toma pospuesta ya se atendió por ahora (vuelve a sonar sola).</summary>
    public bool EstaPendiente => Estado == EstadoToma.Pendiente;

    /// <summary>"Ahora la tomo" solo hasta el máximo de postergaciones; después, solo Tomada o No tomada.</summary>
    public bool PuedePosponer => EsperaRespuesta && VecesQueVolvioASonar < ReglasConfirmacionToma.MaximoPostergaciones;

    public bool MuestraBotones => EsperaRespuesta && !PideHoraReal && !EstaEnviando;
    public bool HayError => MensajeError.Length > 0;
    public bool HayAviso => MensajeAviso.Length > 0;

    /// <summary>El botón "Volver al horario configurado" se ve en los "cada X horas" cuando no hay otra pregunta abierta.</summary>
    public bool MuestraVolverAlHorario => EsCadaXHoras && !OfreceReacomodar && !PideConfirmarHorario && !PideHoraReal && !EstaEnviando;

    [RelayCommand]
    private Task LaTomeAsync()
    {
        // Fuera de los 15 minutos no se marca como tomada sin más: se pide la hora real (la "excepción" del rango).
        if (!ReglasConfirmacionToma.EstaDentroDelRango(_programadaUtc, DateTime.UtcNow))
        {
            PedirHoraReal();
            return Task.CompletedTask;
        }

        return ResponderAsync(EstadoToma.Tomada);
    }

    [RelayCommand]
    private Task NoLaTomeAsync() => ResponderAsync(EstadoToma.NoTomada);

    [RelayCommand]
    private Task AhoraLaTomoAsync() => ResponderAsync(EstadoToma.Pospuesta);

    [RelayCommand]
    private void CancelarHoraReal()
    {
        PideHoraReal = false;
        MensajeAviso = string.Empty;
    }

    [RelayCommand]
    private async Task RegistrarHoraRealAsync()
    {
        // La hora elegida es de hoy, en la hora del celular. DateTimeOffset lleva la zona, así la API la pasa a UTC sin dudas.
        var horaReal = new DateTimeOffset(DateTime.Today.Add(HoraReal));
        if (horaReal > DateTimeOffset.Now)
        {
            MensajeError = "La hora en que la tomaste no puede ser posterior a este momento.";
            return;
        }

        bool aceptada = await EnviarAsync(() => _tomas.RegistrarTomaTardiaAsync(PerfilId, TomaId, horaReal), EstadoToma.Tomada);

        // Diseño §3: si se atrasó y quedan tomas hoy, se ofrece reacomodarlas desde la hora real. Lo decide el usuario.
        // Sin conexión no se ofrece: reacomodar lo hace la API.
        if (aceptada && EsCadaXHoras && _siguientesPendientes > 0)
        {
            TextoReacomodar = _siguientesPendientes == 1
                ? $"Te atrasaste. ¿Reacomodar la toma que queda de hoy a partir de las {horaReal:HH:mm}?"
                : $"Te atrasaste. ¿Reacomodar las {_siguientesPendientes} tomas que quedan de hoy a partir de las {horaReal:HH:mm}?";
            OfreceReacomodar = true;
        }
    }

    [RelayCommand]
    private async Task ReacomodarAsync()
    {
        await EjecutarAsync(async () =>
        {
            var movidas = await _tomas.ReacomodarAsync(PerfilId, TomaId);
            OfreceReacomodar = false;
            MensajeAviso = movidas.Count == 0
                ? "No hizo falta mover ninguna toma."
                : $"Listo: la próxima toma suena a las {TextosDeToma.HoraLocal(movidas.Min(t => t.FechaHoraProgramada))}.";
        });
    }

    [RelayCommand]
    private void NoReacomodar()
    {
        OfreceReacomodar = false;
    }

    /// <summary>
    /// Diseño §4: vuelve las próximas jornadas a la hora configurada. Primero se pide sin confirmar; si el intervalo
    /// queda más corto, la API responde 409 con el aviso y se le pregunta al usuario.
    /// </summary>
    [RelayCommand]
    private Task VolverAlHorarioAsync() => PedirVolverAlHorarioAsync(confirmado: false);

    [RelayCommand]
    private Task ConfirmarHorarioAsync() => PedirVolverAlHorarioAsync(confirmado: true);

    [RelayCommand]
    private void CancelarHorario()
    {
        PideConfirmarHorario = false;
    }

    private async Task PedirVolverAlHorarioAsync(bool confirmado)
    {
        await EjecutarAsync(async () =>
        {
            try
            {
                var movidas = await _tomas.VolverAlHorarioAsync(PerfilId, MedicamentoId, confirmado);
                PideConfirmarHorario = false;
                MensajeAviso = movidas.Count == 0
                    ? "Las próximas tomas ya están en el horario configurado."
                    : "Listo: las próximas tomas vuelven al horario configurado.";
            }
            catch (ErrorDeApiException error) when (error.Estado == 409 && !confirmado)
            {
                // El mensaje de la API ya explica que el intervalo queda más corto y que consulte a su médico.
                AvisoHorario = error.Message;
                PideConfirmarHorario = true;
            }
        });
    }

    // Para las acciones que no son responder: muestra "Registrando…" y deja el error en la tarjeta.
    private async Task EjecutarAsync(Func<Task> accion)
    {
        MensajeError = string.Empty;
        EstaEnviando = true;
        try
        {
            await accion();
        }
        catch (ErrorDeApiException error)
        {
            MensajeError = error.Message;
        }
        finally
        {
            EstaEnviando = false;
        }
    }

    /// <summary>
    /// Responde "La tomé" desde el atajo "Tomé todas". Si la toma está fuera de los 15 minutos, pide la hora real
    /// en esta tarjeta y las demás siguen.
    /// </summary>
    public Task MarcarTomadaAsync() => EsperaRespuesta && !EstaEnviando ? LaTomeAsync() : Task.CompletedTask;

    private Task ResponderAsync(EstadoToma estado)
    {
        return EnviarAsync(() => _tomas.ResponderAsync(PerfilId, TomaId, estado), estado);
    }

    // Manda la respuesta y actualiza la tarjeta. Func<Task<...>> recibe "qué llamar a la API" como parámetro:
    // así responder y registrar la hora real comparten el manejo de errores y del estado.
    // Devuelve true si la API la aceptó en el momento (false si falló o quedó en la cola sin conexión).
    private async Task<bool> EnviarAsync(Func<Task<RespuestaTomaInfo?>> enviar, EstadoToma estadoPedido)
    {
        MensajeError = string.Empty;
        EstaEnviando = true;
        try
        {
            var respuesta = await enviar();
            PideHoraReal = false;

            if (respuesta is null)
            {
                // Sin conexión: quedó en la cola y se manda sola al volver la red.
                Estado = estadoPedido;
                if (estadoPedido == EstadoToma.Pospuesta)
                    VecesQueVolvioASonar++;
                MensajeAviso = "Sin conexión: la respuesta se guardó y se envía cuando vuelva internet.";
            }
            else
            {
                Estado = respuesta.Toma.Estado;
                VecesQueVolvioASonar = respuesta.Toma.VecesQueVolvioASonar;
                MensajeAviso = respuesta.AvisoReposicion
                    ? $"Te quedan pocas de {Nombre}: acordate de reponerla."
                    : string.Empty;
            }

            Respondida?.Invoke(this, EventArgs.Empty);
            return respuesta is not null;
        }
        catch (ErrorDeApiException error)
        {
            // El mensaje ya viene escrito para el usuario (por ejemplo, "No queda stock").
            MensajeError = error.Message;
            return false;
        }
        finally
        {
            EstaEnviando = false;
        }
    }

    private void PedirHoraReal()
    {
        HoraReal = DateTime.Now.TimeOfDay;
        MensajeError = string.Empty;
        MensajeAviso = $"Pasaron más de {ReglasConfirmacionToma.MinutosDeTolerancia} minutos desde las {Hora}. ¿A qué hora la tomaste?";
        PideHoraReal = true;
    }
}
