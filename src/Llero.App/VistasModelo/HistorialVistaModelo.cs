using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pestaña Historial: las tomas del perfil elegido en un período, agrupadas por día, con un resumen por estado,
/// la corrección de una respuesta (solo el titular) y la exportación a PDF.
/// </summary>
public partial class HistorialVistaModelo : ObservableObject
{
    private const int Semana = 0;
    private const int Mes = 1;
    private const int Fechas = 2;

    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioHistorial _historial;
    private readonly IServicioTomas _tomas;
    private IReadOnlyList<TomaInfo> _cargadas = Array.Empty<TomaInfo>();
    private DateOnly _desde;
    private DateOnly _hasta;

    [ObservableProperty] private string _titulo = "Historial";
    [ObservableProperty] private bool _puedeCorregir;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaVacio))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError), nameof(EstaVacio))]
    private string _mensajeError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayMensaje))]
    private string _mensaje = string.Empty;

    [ObservableProperty] private bool _eligeFechas;
    [ObservableProperty] private DateTime _fechaDesde = DateTime.Today.AddDays(-6);
    [ObservableProperty] private DateTime _fechaHasta = DateTime.Today;

    [ObservableProperty] private int _cantidadTomadas;
    [ObservableProperty] private int _cantidadNoTomadas;
    [ObservableProperty] private int _cantidadSinConfirmar;

    // Panel de corrección
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCorreccion))]
    private FilaToma? _enCorreccion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaEnviando))]
    private bool _estaEnviando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayErrorCorreccion))]
    private string _errorCorreccion = string.Empty;

    public ListaDeOpciones<int> Periodos { get; }
    public ObservableCollection<GrupoDeTomas> Grupos { get; } = new();

    public bool HayError => MensajeError.Length > 0;
    public bool HayMensaje => Mensaje.Length > 0;
    public bool EstaVacio => Grupos.Count == 0 && !EstaCargando && !HayError;
    public bool HayCorreccion => EnCorreccion is not null;
    public bool HayErrorCorreccion => ErrorCorreccion.Length > 0;
    public bool NoEstaEnviando => !EstaEnviando;

    public HistorialVistaModelo(PerfilElegido perfilElegido, IServicioHistorial historial, IServicioTomas tomas)
    {
        _perfilElegido = perfilElegido;
        _historial = historial;
        _tomas = tomas;

        Periodos = new ListaDeOpciones<int>(unaSola: true, new[]
        {
            new OpcionDe<int>(Semana, "Esta semana", seleccionada: true),
            new OpcionDe<int>(Mes, "Este mes"),
            new OpcionDe<int>(Fechas, "Elegir fechas")
        });
        Periodos.SeleccionCambiada += async (_, _) =>
        {
            EligeFechas = Periodos.Elegida?.Valor == Fechas;
            if (!EligeFechas)
                await CargarAsync();
        };
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        MensajeError = Mensaje = string.Empty;
        CalcularPeriodo();
        if (_hasta < _desde)
        {
            MensajeError = "La fecha \"hasta\" no puede ser anterior a la fecha \"desde\".";
            return;
        }

        EstaCargando = true;
        try
        {
            await _perfilElegido.AsegurarAsync();
            if (_perfilElegido.Actual is not { } perfil)
                return;

            Titulo = perfil.EsPropio ? "Historial" : $"Historial de {perfil.Nombre}";
            PuedeCorregir = perfil.PuedeEditarPastillero;
            _cargadas = await _historial.ListarAsync(perfil.Id, _desde, _hasta);
            Mostrar();
        }
        catch (ErrorDeApiException ex)
        {
            // Por ejemplo: la API no deja pedir más de 93 días.
            MensajeError = ex.Message;
        }
        finally
        {
            EstaCargando = false;
            OnPropertyChanged(nameof(EstaVacio));
        }
    }

    [RelayCommand]
    private async Task ExportarPdfAsync()
    {
        if (_perfilElegido.Actual is not { } perfil)
            return;

        MensajeError = string.Empty;
        try
        {
            await _historial.ExportarPdfAsync(perfil.Nombre, _desde, _hasta, _cargadas);
        }
        catch (Exception)
        {
            // El PDF lo arma Android (archivos y menú de compartir): cualquier falla se informa sin cerrar la App.
            MensajeError = "No pudimos generar el PDF. Probá de nuevo.";
        }
    }

    /// <summary>Al tocar una toma: abre el panel para corregirla (solo el titular).</summary>
    public void AbrirCorreccion(FilaToma fila)
    {
        if (!PuedeCorregir)
            return;

        ErrorCorreccion = string.Empty;
        EnCorreccion = fila;
    }

    [RelayCommand]
    private void CerrarCorreccion()
    {
        EnCorreccion = null;
    }

    [RelayCommand]
    private Task MarcarTomadaAsync() => CorregirAsync(EstadoToma.Tomada);

    [RelayCommand]
    private Task MarcarNoTomadaAsync() => CorregirAsync(EstadoToma.NoTomada);

    private async Task CorregirAsync(EstadoToma estado)
    {
        if (EnCorreccion is null || _perfilElegido.Actual is not { } perfil)
            return;

        var tomaId = EnCorreccion.Toma.Id;
        ErrorCorreccion = string.Empty;
        EstaEnviando = true;
        try
        {
            var respuesta = await _tomas.CorregirAsync(perfil.Id, tomaId, estado);
            EnCorreccion = null;

            if (respuesta is null)
            {
                // Sin conexión: quedó en la cola y se manda sola. Se muestra ya corregida para no confundir
                // ("with" copia el record TomaInfo cambiando solo el estado).
                _cargadas = _cargadas.Select(t => t.Id == tomaId ? t with { Estado = estado } : t).ToList();
                Mensaje = "Sin conexión: la corrección se guardó y se envía cuando vuelva internet.";
            }
            else
            {
                _cargadas = _cargadas.Select(t => t.Id == respuesta.Toma.Id ? respuesta.Toma : t).ToList();
                Mensaje = respuesta.AvisoReposicion
                    ? $"Corregida. Te quedan pocas de {respuesta.Toma.NombreMedicamento}: acordate de reponerla."
                    : "Listo, la toma quedó corregida.";
            }

            Mostrar();
        }
        catch (ErrorDeApiException ex)
        {
            ErrorCorreccion = ex.Message;
        }
        finally
        {
            EstaEnviando = false;
        }
    }

    private void CalcularPeriodo()
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        (_desde, _hasta) = Periodos.Elegida?.Valor switch
        {
            Mes => (new DateOnly(hoy.Year, hoy.Month, 1), hoy),
            Fechas => (DateOnly.FromDateTime(FechaDesde), DateOnly.FromDateTime(FechaHasta)),
            _ => (hoy.AddDays(-6), hoy)
        };
    }

    // Agrupa por día (el más nuevo arriba) y cuenta los estados para el resumen.
    private void Mostrar()
    {
        Grupos.Clear();
        foreach (var dia in _cargadas.GroupBy(t => t.Jornada).OrderByDescending(g => g.Key))
            Grupos.Add(new GrupoDeTomas(dia.Key, dia.OrderByDescending(t => t.FechaHoraProgramada).Select(t => new FilaToma(t))));

        CantidadTomadas = _cargadas.Count(t => t.Estado == EstadoToma.Tomada);
        CantidadNoTomadas = _cargadas.Count(t => t.Estado == EstadoToma.NoTomada);
        CantidadSinConfirmar = _cargadas.Count(t => t.Estado == EstadoToma.SinConfirmar);
        OnPropertyChanged(nameof(EstaVacio));
    }
}
