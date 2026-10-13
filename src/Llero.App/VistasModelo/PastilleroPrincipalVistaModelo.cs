using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Controles;
using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pantalla principal: el pastillero del usuario y, arriba, tres widgets que salen del modelo
/// (próximo horario, lo de hoy y lo que hay que reponer). No muestra estados de tomas porque
/// todavía no hay servicio de tomas (Tema 3).
/// </summary>
public partial class PastilleroPrincipalVistaModelo : ObservableObject
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly IServicioPastillero _servicioPastillero;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayPastillero), nameof(NoHayPastillero), nameof(PastilleroVacio), nameof(SubtituloPastillero))]
    private Pastillero? _pastillero;

    [ObservableProperty]
    private Casillero? _casilleroSeleccionado;

    [ObservableProperty]
    private string _nombreUsuario = string.Empty;

    [ObservableProperty]
    private string _iniciales = string.Empty;

    [ObservableProperty]
    private bool _usaDatosDeEjemplo;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayPastillero), nameof(NoHayPastillero))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError), nameof(NoHayPastillero))]
    private string _mensajeError = string.Empty;

    // Widgets
    [ObservableProperty] private string _proximoHorario = "—";
    [ObservableProperty] private string _proximoHorarioDetalle = string.Empty;
    [ObservableProperty] private string _cantidadHoy = "0";
    [ObservableProperty] private string _cantidadHoyDetalle = string.Empty;
    [ObservableProperty] private string _cantidadReponer = "0";
    [ObservableProperty] private string _reponerDetalle = string.Empty;
    [ObservableProperty] private bool _hayQueReponer;

    // Panel del casillero seleccionado
    [ObservableProperty] private string _tituloCasillero = string.Empty;
    [ObservableProperty] private bool _casilleroVacio;

    public ObservableCollection<MedicamentoEnCasillero> MedicamentosDelCasillero { get; } = new();

    public bool HayPastillero => Pastillero is not null && !EstaCargando;
    public bool NoHayPastillero => Pastillero is null && !EstaCargando && !HayError;
    public bool PastilleroVacio => Pastillero is { TieneMedicamentos: false };
    public bool HayError => MensajeError.Length > 0;

    public string SubtituloPastillero => Pastillero is null
        ? string.Empty
        : $"{(Pastillero.Modalidad == ModalidadPastillero.Semanal ? "Semanal" : "Diario")} · {Pastillero.Momentos.Count} momentos por día";

    public PastilleroPrincipalVistaModelo(IServicioAutenticacion autenticacion, IServicioPastillero servicioPastillero)
    {
        _autenticacion = autenticacion;
        _servicioPastillero = servicioPastillero;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        var sesion = _autenticacion.SesionActual;
        NombreUsuario = sesion?.Nombre ?? string.Empty;
        Iniciales = CalcularIniciales(NombreUsuario);

        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            var pastilleros = await _servicioPastillero.ObtenerPastillerosAsync();
            UsaDatosDeEjemplo = _servicioPastillero.UsaDatosDeEjemplo;

            // Por ahora se muestra el primero; elegir entre varios va en el panel de modelos.
            Pastillero = pastilleros.FirstOrDefault();
            ActualizarWidgets();
            CasilleroSeleccionado = ElegirCasilleroInicial();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            MensajeError = "No pudimos cargar tu pastillero. Revisá tu conexión y probá de nuevo.";
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    private void CasilleroAnterior() => MoverSeleccion(-1);

    [RelayCommand]
    private void CasilleroSiguiente() => MoverSeleccion(+1);

    public async Task CerrarSesionAsync()
    {
        _autenticacion.CerrarSesion();
        Pastillero = null;
        await Shell.Current.GoToAsync("//ingresar");
    }

    // Lo generan los atributos [ObservableProperty]: se llama cada vez que cambia el casillero seleccionado.
    partial void OnCasilleroSeleccionadoChanged(Casillero? value)
    {
        MedicamentosDelCasillero.Clear();

        if (value is null)
        {
            TituloCasillero = string.Empty;
            CasilleroVacio = false;
            return;
        }

        TituloCasillero = TextosPastillero.DescribirCasillero(value);
        foreach (var medicamento in value.Medicamentos)
            MedicamentosDelCasillero.Add(new MedicamentoEnCasillero(medicamento));

        CasilleroVacio = value.Medicamentos.Count == 0;
    }

    // Permite recorrer los casilleros con botones: la especificación pide que todo se pueda usar sin tocar el dibujo.
    private void MoverSeleccion(int paso)
    {
        if (Pastillero is null)
            return;

        var casilleros = TextosPastillero.CasillerosEnOrden(Pastillero);
        int actual = CasilleroSeleccionado is null ? -1 : casilleros.ToList().IndexOf(CasilleroSeleccionado);

        // El % con suma hace que después del último vuelva al primero (y al revés).
        int siguiente = (actual + paso + casilleros.Count) % casilleros.Count;
        CasilleroSeleccionado = casilleros[siguiente];
    }

    private void ActualizarWidgets()
    {
        if (Pastillero is null)
            return;

        var ahora = TimeOnly.FromDateTime(DateTime.Now);
        var hoy = DateTime.Today.DayOfWeek;

        // En un pastillero diario el único casillero de cada momento vale para todos los días (Dia == null).
        var casillerosDeHoy = Pastillero.Casilleros
            .Where(c => c.Dia is null || c.Dia == hoy)
            .Where(c => c.Medicamentos.Count > 0)
            .OrderBy(c => c.Momento.HoraConfigurada)
            .ToList();

        var proximo = casillerosDeHoy.FirstOrDefault(c => c.Momento.HoraConfigurada > ahora);
        if (proximo is null)
        {
            ProximoHorario = "—";
            ProximoHorarioDetalle = casillerosDeHoy.Count == 0 ? "Hoy no hay medicamentos" : "No quedan horarios hoy";
        }
        else
        {
            ProximoHorario = TextosPastillero.Hora(proximo.Momento.HoraConfigurada);
            ProximoHorarioDetalle = $"{TextosPastillero.NombreMomento(proximo.Momento.Identificador)} · {Contar(proximo.Medicamentos.Count, "medicamento", "medicamentos")}";
        }

        int unidadesHoy = casillerosDeHoy.Sum(c => c.Medicamentos.Count);
        CantidadHoy = unidadesHoy.ToString();
        CantidadHoyDetalle = $"{(unidadesHoy == 1 ? "medicamento" : "medicamentos")} en {Contar(casillerosDeHoy.Count, "momento", "momentos")}";

        // Distinct: el mismo medicamento está en varios casilleros, pero se cuenta una vez.
        var paraReponer = Pastillero.Casilleros
            .SelectMany(c => c.Medicamentos)
            .Distinct()
            .Where(m => m.Stock <= m.UmbralReposicion)
            .ToList();

        HayQueReponer = paraReponer.Count > 0;
        CantidadReponer = paraReponer.Count.ToString();
        ReponerDetalle = HayQueReponer
            ? string.Join("\n", paraReponer.Select(m => $"{m.Nombre}: quedan {m.Stock}"))
            : "Stock suficiente";
    }

    // Arranca mostrando el próximo horario de hoy; si no hay, el primer casillero de hoy.
    private Casillero? ElegirCasilleroInicial()
    {
        if (Pastillero is null)
            return null;

        var ahora = TimeOnly.FromDateTime(DateTime.Now);
        var hoy = DateTime.Today.DayOfWeek;
        var deHoy = TextosPastillero.CasillerosEnOrden(Pastillero).Where(c => c.Dia is null || c.Dia == hoy).ToList();

        return deHoy.FirstOrDefault(c => c.Medicamentos.Count > 0 && c.Momento.HoraConfigurada > ahora)
            ?? deHoy.FirstOrDefault()
            ?? Pastillero.Casilleros.FirstOrDefault();
    }

    private static string Contar(int cantidad, string singular, string plural) => $"{cantidad} {(cantidad == 1 ? singular : plural)}";

    // "Pedro Vanni" → "PV". Si no hay nombre, el avatar muestra "?".
    private static string CalcularIniciales(string nombre)
    {
        var palabras = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var iniciales = string.Concat(palabras.Take(2).Select(p => char.ToUpperInvariant(p[0])));
        return iniciales.Length > 0 ? iniciales : "?";
    }
}
