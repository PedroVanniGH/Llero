using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.VistasModelo;

/// <summary>
/// El detalle de una receta. Si está pendiente y quien mira es el titular, primero se revisa: la API devuelve
/// los avisos para mostrar antes de aplicar o, si algo lo impide, un ErrorDeApiException que se muestra como
/// bloqueo (sin botón para aplicar). El profesional puede anularla si todavía no está anulada; si no la emitió
/// él, la API lo rechaza y se muestra su mensaje (la App no sabe el id del usuario, así que no lo compara).
/// </summary>
public partial class RecetaVistaModelo : ObservableObject, IQueryAttributable
{
    public const string ParametroReceta = "receta";

    private readonly IServicioRecetas _recetas;
    private readonly PerfilElegido _perfilElegido;
    private RecetaInfo? _receta;

    [ObservableProperty] private string _profesional = string.Empty;
    [ObservableProperty] private string _fecha = string.Empty;
    [ObservableProperty] private string _estado = string.Empty;
    [ObservableProperty] private string _observaciones = string.Empty;
    [ObservableProperty] private bool _hayObservaciones;

    [ObservableProperty] private bool _puedeAplicar;
    [ObservableProperty] private bool _puedeAnular;

    /// <summary>"Anular receta" para el profesional, "Dejar esta receta" para el titular: hacen lo mismo.</summary>
    [ObservableProperty] private string _textoBotonAnular = "Anular receta";
    [ObservableProperty] private bool _hayAdvertencias;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayBloqueo))]
    private string _bloqueo = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AplicarCommand), nameof(AnularCommand))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayMensaje))]
    private string _mensaje = string.Empty;

    public ObservableCollection<FilaIndicacion> Medicamentos { get; } = new();
    public ObservableCollection<string> Advertencias { get; } = new();

    public bool HayBloqueo => Bloqueo.Length > 0;
    public bool HayError => MensajeError.Length > 0;
    public bool HayMensaje => Mensaje.Length > 0;
    private bool NoEstaOcupado => !EstaOcupado;

    public RecetaVistaModelo(IServicioRecetas recetas, PerfilElegido perfilElegido)
    {
        _recetas = recetas;
        _perfilElegido = perfilElegido;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ParametroReceta, out var valor) && valor is RecetaInfo receta)
            _ = CargarAsync(receta);
    }

    private async Task CargarAsync(RecetaInfo receta)
    {
        Mostrar(receta);
        EstaOcupado = true;
        try
        {
            // Se pide de nuevo por si cambió (por ejemplo, la anularon mientras tanto).
            Mostrar(await _recetas.ObtenerAsync(receta.PerfilId, receta.Id));
            await RevisarAsync();
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    // Solo el titular aplica, y solo si está pendiente. La revisión trae los avisos; si lanza, es un bloqueo.
    private async Task RevisarAsync()
    {
        Advertencias.Clear();
        HayAdvertencias = false;
        Bloqueo = string.Empty;
        PuedeAplicar = false;

        bool esTitular = _perfilElegido.Actual?.PuedeEditarPastillero == true;
        if (_receta is not { EstaPendienteDeAplicar: true } || !esTitular)
            return;

        try
        {
            var revision = await _recetas.RevisarAsync(_receta.PerfilId, _receta.Id);
            foreach (var advertencia in revision.Advertencias)
                Advertencias.Add(advertencia);
            HayAdvertencias = Advertencias.Count > 0;
            PuedeAplicar = true;
        }
        catch (ErrorDeApiException ex)
        {
            Bloqueo = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task AplicarAsync()
    {
        if (_receta is null)
            return;

        MensajeError = Mensaje = string.Empty;
        EstaOcupado = true;
        try
        {
            Mostrar(await _recetas.AplicarAsync(_receta.PerfilId, _receta.Id));
            PuedeAplicar = false;
            HayAdvertencias = false;
            Mensaje = "Listo: los medicamentos de la receta ya están en tu pastillero y van a sonar.";
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task AnularAsync()
    {
        if (_receta is null)
            return;

        bool laDejaElPaciente = _perfilElegido.Actual?.PuedeEditarPastillero == true;
        bool confirma = laDejaElPaciente
            ? await Shell.Current.DisplayAlertAsync(
                "¿Dejar esta receta?",
                "Sus medicamentos salen del pastillero y dejan de sonar. La receta queda en el historial como dejada por vos.",
                "Dejar receta", "Cancelar")
            : await Shell.Current.DisplayAlertAsync(
                "¿Anular la receta?",
                "Sus medicamentos dejan de sonar. La receta queda en el historial.",
                "Anular", "Cancelar");
        if (!confirma)
            return;

        MensajeError = Mensaje = string.Empty;
        EstaOcupado = true;
        try
        {
            await _recetas.AnularAsync(_receta.PerfilId, _receta.Id);
            Mostrar(await _recetas.ObtenerAsync(_receta.PerfilId, _receta.Id));
            Mensaje = laDejaElPaciente ? "Dejaste la receta: sus medicamentos ya no están en el pastillero." : "La receta quedó anulada.";
        }
        catch (ErrorDeApiException ex)
        {
            // Por ejemplo, si la emitió otro profesional: la regla la decide la API.
            MensajeError = ex.Message;
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    private void Mostrar(RecetaInfo receta)
    {
        _receta = receta;
        Profesional = receta.ProfesionalNombre;
        var emision = DateTime.SpecifyKind(receta.FechaHoraEmision, DateTimeKind.Utc).ToLocalTime();
        Fecha = $"Emitida el {emision:dd/MM/yyyy} a las {emision:HH:mm}";
        Estado = FilaReceta.TextoEstado(receta);
        Observaciones = receta.Observaciones;
        HayObservaciones = receta.Observaciones.Length > 0;
        // El profesional la anula; el titular la puede dejar (por ejemplo, si se desvinculó del profesional).
        var perfil = _perfilElegido.Actual;
        PuedeAnular = !receta.EstaAnulada && (perfil?.PuedeEmitirRecetas == true || perfil?.PuedeEditarPastillero == true);
        TextoBotonAnular = perfil?.PuedeEditarPastillero == true ? "Dejar esta receta" : "Anular receta";

        Medicamentos.Clear();
        foreach (var indicacion in receta.Indicaciones)
            Medicamentos.Add(new FilaIndicacion(indicacion));
    }
}
