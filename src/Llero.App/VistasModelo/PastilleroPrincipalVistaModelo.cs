using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Controles;
using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pantalla principal: el pastillero del usuario y, arriba, los widgets que salen del modelo
/// (una tarjeta por pastilla cargada, con su stock, y la próxima toma). No muestra estados de tomas
/// porque todavía no hay servicio de tomas (Tema 3).
/// </summary>
public partial class PastilleroPrincipalVistaModelo : ObservableObject
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly IServicioPastillero _servicioPastillero;
    private readonly SincronizadorDeAlarmas _alarmas;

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

    // Encabezado
    [ObservableProperty] private string _fechaHoy = string.Empty;

    // Widget de la próxima toma
    [ObservableProperty] private string _proximaTomaEtiqueta = "Próxima toma";
    [ObservableProperty] private string _proximaTomaValor = string.Empty;

    // Panel de la cajita seleccionada: el día arriba y el momento abajo, y la descripción completa para TalkBack.
    [ObservableProperty] private string _tituloCasillero = string.Empty;
    [ObservableProperty] private string _diaCasillero = string.Empty;
    [ObservableProperty] private string _momentoCasillero = string.Empty;
    [ObservableProperty] private bool _casilleroVacio;

    /// <summary>Widgets de "Tus pastillas": una tarjeta por cada medicamento cargado en el pastillero.</summary>
    public ObservableCollection<MedicamentoResumen> Pastillas { get; } = new();

    public ObservableCollection<MedicamentoResumen> MedicamentosDelCasillero { get; } = new();

    public bool HayPastillero => Pastillero is not null && !EstaCargando;
    public bool NoHayPastillero => Pastillero is null && !EstaCargando && !HayError;
    public bool PastilleroVacio => Pastillero is { TieneMedicamentos: false };
    public bool HayError => MensajeError.Length > 0;

    public string SubtituloPastillero => Pastillero is null
        ? string.Empty
        : $"{(Pastillero.Modalidad == ModalidadPastillero.Semanal ? "Semanal" : "Diario")} · {Pastillero.Momentos.Count} momentos por día";

    public PastilleroPrincipalVistaModelo(IServicioAutenticacion autenticacion, IServicioPastillero servicioPastillero, SincronizadorDeAlarmas alarmas)
    {
        _autenticacion = autenticacion;
        _servicioPastillero = servicioPastillero;
        _alarmas = alarmas;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        var sesion = _autenticacion.SesionActual;
        NombreUsuario = sesion?.Nombre ?? string.Empty;
        Iniciales = CalcularIniciales(NombreUsuario);
        FechaHoy = TextosPastillero.FechaLarga(DateTime.Today);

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
        // Cerrar sesión a propósito cancela las alarmas de esta cuenta (si solo vence el token, siguen sonando).
        await _alarmas.DetenerAsync();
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
            TituloCasillero = DiaCasillero = MomentoCasillero = string.Empty;
            CasilleroVacio = false;
            return;
        }

        TituloCasillero = TextosPastillero.DescribirCasillero(value);
        DiaCasillero = value.Dia == DateTime.Today.DayOfWeek
            ? $"{TextosPastillero.NombreDia(value.Dia)} · Hoy"
            : TextosPastillero.NombreDia(value.Dia);
        MomentoCasillero = $"{TextosPastillero.NombreMomento(value.Momento.Parte)} · {TextosPastillero.Hora(value.Momento.HoraConfigurada)}";
        foreach (var medicamento in value.Medicamentos)
            MedicamentosDelCasillero.Add(new MedicamentoResumen(medicamento));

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
        Pastillas.Clear();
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
            ProximaTomaEtiqueta = "Próxima toma";
            ProximaTomaValor = casillerosDeHoy.Count == 0 ? "Hoy no hay medicamentos" : "No quedan tomas hoy";
        }
        else
        {
            // Con un solo medicamento se muestra su nombre; con varios, cuántos son.
            string que = proximo.Medicamentos.Count == 1
                ? proximo.Medicamentos[0].Nombre
                : Contar(proximo.Medicamentos.Count, "medicamento", "medicamentos");
            ProximaTomaEtiqueta = $"Próxima toma · {TextosPastillero.NombreMomento(proximo.Momento.Parte)}";
            ProximaTomaValor = $"{TextosPastillero.Hora(proximo.Momento.HoraConfigurada)} · {que}";
        }

        // Distinct: el mismo medicamento está en varios casilleros, pero se muestra una sola tarjeta.
        foreach (var medicamento in Pastillero.Casilleros.SelectMany(c => c.Medicamentos).Distinct())
            Pastillas.Add(new MedicamentoResumen(medicamento));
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
