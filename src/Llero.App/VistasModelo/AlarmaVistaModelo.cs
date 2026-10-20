using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pantalla de alarma (diseño §7): una tarjeta por medicamento que suena a la misma hora y el atajo "Tomé todas".
/// Lee las tomas guardadas en el teléfono, así se abre aunque no haya internet. Recibe los Ids por la navegación
/// del Shell (IQueryAttributable): AppShell navega a "alarma" con el parámetro "tomas".
/// </summary>
public partial class AlarmaVistaModelo : ObservableObject, IQueryAttributable
{
    /// <summary>Nombre del parámetro de navegación con los Ids de las tomas.</summary>
    public const string ParametroTomas = "tomas";

    private readonly AlmacenDeTomas _almacen;
    private readonly IServicioTomas _tomas;
    private readonly IProgramadorDeAlarmas _programador;
    private IReadOnlyList<Guid> _tomaIds = Array.Empty<Guid>();

    public ObservableCollection<FilaAlarma> Filas { get; } = new();

    [ObservableProperty]
    private string _horaDeLaAlarma = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayVariasPendientes), nameof(HayPendientes), nameof(TodasAtendidas), nameof(PuedeVolver))]
    private int _cantidadPendientes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoSeEncontraron), nameof(TodasAtendidas), nameof(PuedeVolver))]
    private bool _estaCargando = true;

    public bool HayPendientes => CantidadPendientes > 0;

    /// <summary>Se respondieron todas (las pospuestas cuentan: vuelven a sonar solas).</summary>
    public bool TodasAtendidas => !EstaCargando && Filas.Count > 0 && CantidadPendientes == 0;

    /// <summary>El botón para volver aparece cuando no hay nada pendiente (o no se encontraron las tomas).</summary>
    public bool PuedeVolver => !EstaCargando && CantidadPendientes == 0;

    /// <summary>"Tomé todas" solo tiene sentido con más de una pendiente.</summary>
    public bool HayVariasPendientes => CantidadPendientes > 1;

    /// <summary>Las tomas ya no están en el teléfono (por ejemplo, se cerró sesión): se avisa en vez de mostrar una pantalla vacía.</summary>
    public bool NoSeEncontraron => !EstaCargando && Filas.Count == 0;

    public AlarmaVistaModelo(AlmacenDeTomas almacen, IServicioTomas tomas, IProgramadorDeAlarmas programador)
    {
        _almacen = almacen;
        _tomas = tomas;
        _programador = programador;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ParametroTomas, out var valor) && valor is IReadOnlyList<Guid> tomaIds)
            _ = CargarAsync(tomaIds);
    }

    private async Task CargarAsync(IReadOnlyList<Guid> tomaIds)
    {
        _tomaIds = tomaIds;
        EstaCargando = true;

        foreach (var fila in Filas)
            fila.Respondida -= AlResponderUnaFila;
        Filas.Clear();

        var guardadas = await _almacen.LeerAsync();
        foreach (var guardada in guardadas.Where(g => tomaIds.Contains(g.Toma.Id)).OrderBy(g => g.Toma.NombreMedicamento))
        {
            var toma = guardada.Toma;

            // "Cada X horas" = el medicamento tiene alguna toma con número mayor a 1 (en hora fija siempre es 1).
            bool esCadaXHoras = guardadas.Any(g => g.Toma.MedicamentoId == toma.MedicamentoId && g.Toma.NumeroDeToma > 1);

            // Las que siguen en la misma jornada (mismo casillero) y todavía no tienen respuesta: las que se pueden reacomodar.
            int siguientesPendientes = guardadas.Count(g => g.Toma.MedicamentoId == toma.MedicamentoId
                && g.Toma.Jornada == toma.Jornada
                && g.Toma.ParteDelDia == toma.ParteDelDia
                && g.Toma.NumeroDeToma > toma.NumeroDeToma
                && g.Toma.EsperaRespuesta);

            var fila = new FilaAlarma(guardada, _tomas, esCadaXHoras, siguientesPendientes);
            fila.Respondida += AlResponderUnaFila;
            Filas.Add(fila);
        }

        HoraDeLaAlarma = Filas.FirstOrDefault()?.Hora ?? string.Empty;
        EstaCargando = false;
        ActualizarPendientes();
    }

    /// <summary>"Tomé todas": responde cada toma por separado; si una falla, el error queda en su tarjeta.</summary>
    [RelayCommand]
    private async Task TomeTodasAsync()
    {
        // ToList: se recorre una copia, porque responder cambia el estado de las filas.
        foreach (var fila in Filas.Where(f => f.EsperaRespuesta).ToList())
            await fila.MarcarTomadaAsync();
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    private void AlResponderUnaFila(object? sender, EventArgs e)
    {
        ActualizarPendientes();
    }

    // Cuando no queda ninguna sin atender, la notificación se cierra (deja de sonar).
    private void ActualizarPendientes()
    {
        CantidadPendientes = Filas.Count(f => f.EstaPendiente);
        OnPropertyChanged(nameof(NoSeEncontraron));
        OnPropertyChanged(nameof(TodasAtendidas));

        if (!EstaCargando && Filas.Count > 0 && CantidadPendientes == 0)
            _programador.CerrarAviso(_tomaIds);
    }
}
