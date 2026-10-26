using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.VistasModelo;

/// <summary>
/// Asignar pastillas a una cajita, con botones (la especificación pide que todo se pueda usar sin arrastrar).
/// Arriba lo que ya tiene la cajita, con "Quitar"; abajo los demás medicamentos del perfil, con "Agregar".
/// Solo la abre el titular. Si la API rechaza algo (por ejemplo, un "cada X horas" en dos cajitas del mismo día),
/// se muestra su mensaje.
/// </summary>
public partial class AsignarCasilleroVistaModelo : ObservableObject, IQueryAttributable
{
    public const string ParametroPastillero = "pastillero";
    public const string ParametroCasillero = "casillero";

    private readonly IServicioPastilleros _pastilleros;
    private readonly IServicioMedicamentos _medicamentos;
    private PastilleroInfo? _pastillero;
    private Guid _casilleroId;
    private IReadOnlyList<MedicamentoInfo> _todos = Array.Empty<MedicamentoInfo>();

    [ObservableProperty] private string _titulo = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaOcupado))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty] private bool _cajitaVacia;
    [ObservableProperty] private bool _noHayParaAgregar;

    public ObservableCollection<FilaAsignacion> EnLaCajita { get; } = new();
    public ObservableCollection<FilaAsignacion> ParaAgregar { get; } = new();

    public bool HayError => MensajeError.Length > 0;
    public bool NoEstaOcupado => !EstaOcupado;

    public AsignarCasilleroVistaModelo(IServicioPastilleros pastilleros, IServicioMedicamentos medicamentos)
    {
        _pastilleros = pastilleros;
        _medicamentos = medicamentos;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ParametroPastillero, out var pastillero) && pastillero is PastilleroInfo info
            && query.TryGetValue(ParametroCasillero, out var casillero) && casillero is Guid casilleroId)
        {
            _pastillero = info;
            _casilleroId = casilleroId;
            _ = CargarAsync();
        }
    }

    // Cada vez que se vuelve (por ejemplo, después de cambiar los días de un medicamento) se piden datos frescos.
    public async Task CargarAsync()
    {
        if (_pastillero is null)
            return;

        MensajeError = string.Empty;
        EstaOcupado = true;
        try
        {
            _pastillero = await _pastilleros.ObtenerAsync(_pastillero.PerfilId, _pastillero.Id);
            _todos = (await _medicamentos.ListarAsync(_pastillero.PerfilId)).Where(m => !m.EstaDeBaja).ToList();
            Mostrar();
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

    [RelayCommand]
    private Task AgregarAsync(FilaAsignacion fila) =>
        CambiarAsync(() => _pastilleros.AgregarMedicamentoAsync(_pastillero!.PerfilId, _pastillero.Id, _casilleroId, fila.Info.Id));

    /// <summary>
    /// "Poner en todos sus días": lo agrega en el mismo momento de cada día configurado del medicamento que todavía no
    /// lo tiene, así no hay que entrar cajita por cajita. Si la API rechaza un día (por ejemplo, un cada X horas que ese
    /// día ya está en otra cajita), sigue con los demás y al final cuenta cuáles no se pudieron.
    /// </summary>
    [RelayCommand]
    private async Task CompletarSemanaAsync(FilaAsignacion fila)
    {
        if (_pastillero is null || EstaOcupado)
            return;

        var casillero = _pastillero.Casilleros.FirstOrDefault(c => c.Id == _casilleroId);
        if (casillero is null)
            return;

        MensajeError = string.Empty;
        EstaOcupado = true;
        var rechazos = new List<string>();
        try
        {
            foreach (var destino in CajitasQueFaltan(casillero, fila.Info))
            {
                try
                {
                    _pastillero = await _pastilleros.AgregarMedicamentoAsync(_pastillero.PerfilId, _pastillero.Id, destino.Id, fila.Info.Id);
                }
                catch (ErrorDeApiException ex)
                {
                    rechazos.Add($"{TextosPastillero.NombreDia(destino.Dia)}: {ex.Message}");
                }
            }

            Mostrar();
            if (rechazos.Count > 0)
                MensajeError = string.Join(Environment.NewLine, rechazos);
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    [RelayCommand]
    private Task QuitarAsync(FilaAsignacion fila) =>
        CambiarAsync(() => _pastilleros.QuitarMedicamentoAsync(_pastillero!.PerfilId, _pastillero.Id, _casilleroId, fila.Info.Id));

    /// <summary>"Cambiar los días": abre el medicamento para editarlo; al volver, la lista se recarga.</summary>
    [RelayCommand]
    private async Task CambiarDiasAsync(FilaAsignacion fila)
    {
        await Shell.Current.GoToAsync("medicamento", new ShellNavigationQueryParameters
        {
            [MedicamentoVistaModelo.ParametroPerfil] = fila.Info.PerfilId,
            [MedicamentoVistaModelo.ParametroMedicamento] = fila.Info.Id
        });
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    // Agregar y quitar comparten esto: Func<Task<PastilleroInfo>> recibe "qué pedirle a la API" y la respuesta
    // trae el pastillero actualizado, con el que se rearman las listas.
    private async Task CambiarAsync(Func<Task<PastilleroInfo>> pedido)
    {
        if (_pastillero is null || EstaOcupado)
            return;

        MensajeError = string.Empty;
        EstaOcupado = true;
        try
        {
            _pastillero = await pedido();
            Mostrar();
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

    private void Mostrar()
    {
        var casillero = _pastillero!.Casilleros.FirstOrDefault(c => c.Id == _casilleroId);
        EnLaCajita.Clear();
        ParaAgregar.Clear();
        if (casillero is null)
        {
            MensajeError = "Esta cajita ya no existe en el pastillero. Volvé y elegí otra.";
            return;
        }

        var momento = _pastillero.Momentos.First(m => m.Id == casillero.MomentoId);
        Titulo = $"{TextosPastillero.NombreDia(casillero.Dia)} · {TextosPastillero.NombreMomento(momento.Parte)} · {TextosPastillero.Hora(momento.HoraConfigurada)}";

        var enLaCajita = casillero.Medicamentos.Select(m => m.Id).ToHashSet();
        foreach (var medicamento in _todos.OrderBy(m => m.Nombre))
        {
            if (enLaCajita.Contains(medicamento.Id))
                EnLaCajita.Add(new FilaAsignacion(medicamento, casillero.Dia, momento.HoraConfigurada,
                    CajitasQueFaltan(casillero, medicamento).Count > 0));
            else
                ParaAgregar.Add(new FilaAsignacion(medicamento, casillero.Dia, momento.HoraConfigurada));
        }

        CajitaVacia = EnLaCajita.Count == 0;
        NoHayParaAgregar = ParaAgregar.Count == 0;
    }

    // Las cajitas del mismo momento, en los otros días del medicamento, donde todavía no está.
    // En el pastillero diario (Dia null) no hay otros días: devuelve vacío.
    private List<CasilleroInfo> CajitasQueFaltan(CasilleroInfo casillero, MedicamentoInfo medicamento)
    {
        if (casillero.Dia is null)
            return new List<CasilleroInfo>();

        return _pastillero!.Casilleros
            .Where(c => c.MomentoId == casillero.MomentoId && c.Id != casillero.Id
                && c.Dia is DayOfWeek dia && medicamento.DiasDeLaSemana.Contains(dia)
                && c.Medicamentos.All(m => m.Id != medicamento.Id))
            .ToList();
    }
}
