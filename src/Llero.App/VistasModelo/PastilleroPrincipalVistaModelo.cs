using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pantalla principal (Inicio): el pastillero del perfil elegido y, arriba, los widgets (tus pastillas y la
/// próxima toma). Lo que se puede hacer depende del perfil (<see cref="PerfilResumen"/>): el titular asigna
/// pastillas, el profesional emite recetas y el cuidador solo mira. Las reglas las controla la API; acá solo
/// se ocultan los botones que no corresponden.
/// </summary>
public partial class PastilleroPrincipalVistaModelo : ObservableObject
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioPastilleros _pastilleros;
    private readonly IServicioMedicamentos _medicamentos;
    private readonly IServicioHistorial _historial;
    private readonly SincronizadorDeAlarmas _alarmas;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Pastillero), nameof(HayPastillero), nameof(NoHayPastillero), nameof(PastilleroVacio), nameof(SubtituloPastillero), nameof(PuedeGirar))]
    private PastilleroDibujado? _dibujado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeAsignar))]
    private Casillero? _casilleroSeleccionado;

    [ObservableProperty]
    private string _nombreUsuario = string.Empty;

    [ObservableProperty]
    private string _iniciales = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayPastillero), nameof(NoHayPastillero), nameof(HayPastillas), nameof(MuestraBandeja))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError), nameof(NoHayPastillero))]
    private string _mensajeError = string.Empty;

    [ObservableProperty] private string _fechaHoy = string.Empty;

    // Perfil elegido
    [ObservableProperty] private string _nombrePerfil = string.Empty;
    [ObservableProperty] private string _relacionPerfil = string.Empty;
    [ObservableProperty] private bool _hayVariosPerfiles;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeAsignar), nameof(EsSoloLectura), nameof(MuestraRecetas), nameof(TextoSinPastillero))]
    private bool _puedeEditar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsSoloLectura), nameof(MuestraRecetas), nameof(TextoSoloLectura))]
    private bool _esProfesional;

    // Widget de la próxima toma
    [ObservableProperty] private string _proximaTomaEtiqueta = "Próxima toma";
    [ObservableProperty] private string _proximaTomaValor = string.Empty;

    // Panel de la cajita seleccionada: el día arriba y el momento abajo, y la descripción completa para TalkBack.
    [ObservableProperty] private string _tituloCasillero = string.Empty;
    [ObservableProperty] private string _diaCasillero = string.Empty;
    [ObservableProperty] private string _momentoCasillero = string.Empty;
    [ObservableProperty] private bool _casilleroVacio;

    // Zoom y orientación del dibujo (con botones: la especificación pide no depender de gestos como pellizcar)
    private static readonly double[] NivelesDeZoom = { 1.0, 1.25, 1.5, 1.75, 2.0 };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoZoom))]
    [NotifyCanExecuteChangedFor(nameof(AcercarCommand), nameof(AlejarCommand))]
    private double _zoom = 1.0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoGirar))]
    private OrientacionPastillero _orientacion = OrientacionPastillero.Horizontal;

    // Modo de carga: con botones (+ Asignar) o arrastrando pastillas a las cajitas. Se recuerda en el teléfono.
    private const string ClaveModoArrastrar = "pastillero.cargar_arrastrando";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraBandeja))]
    private bool _modoArrastrar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayAvisoArrastre))]
    private string _avisoArrastre = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayErrorArrastre))]
    private string _errorArrastre = string.Empty;

    public ListaDeOpciones<bool> ModosDeCarga { get; }

    /// <summary>La bandeja de pastillas para arrastrar: solo el titular, en modo arrastrar y con pastillero.</summary>
    public bool MuestraBandeja => ModoArrastrar && PuedeEditar && HayPastillero && HayPastillas;
    public bool HayAvisoArrastre => AvisoArrastre.Length > 0;
    public bool HayErrorArrastre => ErrorArrastre.Length > 0;

    public string TextoZoom => $"{Zoom * 100:0} %";

    /// <summary>Qué hace el botón Girar, en palabras (para TalkBack).</summary>
    public string TextoGirar => Orientacion == OrientacionPastillero.Horizontal
        ? "Mostrar los días uno debajo del otro"
        : "Mostrar los días uno al lado del otro";

    /// <summary>Un pastillero armado como el físico se muestra tal cual es: no se gira.</summary>
    public bool PuedeGirar => Dibujado?.Grilla is null;

    // Avisos al cuidador (tomas No tomada o Sin confirmar de los perfiles que cuida)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayAvisos))]
    private int _cantidadAvisos;

    [ObservableProperty] private string _tituloAvisos = string.Empty;

    /// <summary>Widgets de "Tus pastillas": una tarjeta por medicamento activo del perfil.</summary>
    public ObservableCollection<MedicamentoResumen> Pastillas { get; } = new();

    public ObservableCollection<MedicamentoResumen> MedicamentosDelCasillero { get; } = new();

    /// <summary>Una línea por aviso, con el estado escrito (la información nunca va solo por color).</summary>
    public ObservableCollection<string> Avisos { get; } = new();

    public Pastillero? Pastillero => Dibujado?.Pastillero;
    public bool HayPastillero => Pastillero is not null && !EstaCargando;
    public bool NoHayPastillero => Pastillero is null && !EstaCargando && !HayError;
    public bool PastilleroVacio => Pastillero is { TieneMedicamentos: false };
    public bool HayError => MensajeError.Length > 0;
    public bool HayAvisos => CantidadAvisos > 0;
    public bool PuedeAsignar => PuedeEditar && CasilleroSeleccionado is not null;
    public bool EsSoloLectura => !PuedeEditar;

    /// <summary>El titular aplica recetas y el profesional las emite: los dos ven el botón "Recetas".</summary>
    public bool MuestraRecetas => PuedeEditar || EsProfesional;

    public string TextoSoloLectura => EsProfesional
        ? "Podés ver su pastillero y su historial, y emitirle recetas."
        : "Solo lectura: ves su pastillero y su historial, pero no podés cambiarlos.";

    public string TituloSinPastillero => PuedeEditar ? "Todavía no hay un pastillero" : $"{NombrePerfil} todavía no tiene un pastillero";

    public string TextoSinPastillero => PuedeEditar
        ? "Armalo eligiendo cuántos días y momentos tiene."
        : "Cuando lo arme, lo vas a ver acá.";

    public bool HayPastillas => Pastillas.Count > 0 && !EstaCargando;

    public string SubtituloPastillero => Pastillero is null
        ? string.Empty
        : $"{(Pastillero.Modalidad == ModalidadPastillero.Semanal ? "Semanal" : "Diario")} · {Pastillero.Momentos.Count} momentos por día";

    public PastilleroPrincipalVistaModelo(
        IServicioAutenticacion autenticacion,
        PerfilElegido perfilElegido,
        IServicioPastilleros pastilleros,
        IServicioMedicamentos medicamentos,
        IServicioHistorial historial,
        SincronizadorDeAlarmas alarmas)
    {
        _autenticacion = autenticacion;
        _perfilElegido = perfilElegido;
        _pastilleros = pastilleros;
        _medicamentos = medicamentos;
        _historial = historial;
        _alarmas = alarmas;

        _modoArrastrar = Preferences.Default.Get(ClaveModoArrastrar, false);
        ModosDeCarga = new ListaDeOpciones<bool>(unaSola: true, new[]
        {
            new OpcionDe<bool>(false, "Botones", seleccionada: !_modoArrastrar),
            new OpcionDe<bool>(true, "Arrastrar", seleccionada: _modoArrastrar)
        });
        ModosDeCarga.SeleccionCambiada += (_, _) =>
        {
            ModoArrastrar = ModosDeCarga.Elegida?.Valor == true;
            Preferences.Default.Set(ClaveModoArrastrar, ModoArrastrar);
        };
    }

    /// <summary>
    /// Se soltó una pastilla arrastrada sobre una cajita: se agrega con la API (con los Ids reales) y se redibuja.
    /// Si el día de la cajita no está entre los días del medicamento, se avisa pero queda cargada (como en Asignar).
    /// </summary>
    public async Task SoltarAsync(MedicamentoResumen medicamento, Casillero casillero)
    {
        if (!PuedeEditar || Dibujado is null || medicamento.Info is null || _perfilElegido.Actual is not { } perfil)
            return;

        AvisoArrastre = ErrorArrastre = string.Empty;
        var casilleroId = Dibujado.InfoDe(casillero).Id;
        try
        {
            var pastillero = await _pastilleros.AgregarMedicamentoAsync(perfil.Id, Dibujado.Info.Id, casilleroId, medicamento.Info.Id);
            Dibujado = new PastilleroDibujado(pastillero);
            ActualizarProximaToma();
            CasilleroSeleccionado = Dibujado.CasilleroDe(casilleroId);

            var fila = new FilaAsignacion(medicamento.Info, casillero.Dia, casillero.Momento.HoraConfigurada);
            AvisoArrastre = fila.HayAviso
                ? fila.Aviso
                : $"Listo: {medicamento.Nombre} quedó en {TextosPastillero.DescribirCasillero(CasilleroSeleccionado!)}. {fila.Horario}".TrimEnd();
        }
        catch (ErrorDeApiException ex)
        {
            ErrorArrastre = ex.Message;
        }
    }

    /// <summary>Los perfiles para el selector, ya con el texto de la relación ("Rosa · Lo cuidás").</summary>
    public IReadOnlyList<PerfilResumen> Perfiles => _perfilElegido.Todos;

    [RelayCommand]
    private async Task CargarAsync()
    {
        NombreUsuario = _autenticacion.SesionActual?.Nombre ?? string.Empty;
        Iniciales = TextosDePerfil.Iniciales(NombreUsuario);
        FechaHoy = TextosPastillero.FechaLarga(DateTime.Today);

        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            await _perfilElegido.ActualizarAsync();
            await CargarPerfilAsync();
            await CargarAvisosAsync();
        }
        catch (ErrorDeApiException ex)
        {
            // El mensaje ya viene escrito para el usuario (sin conexión, sin permiso, etc.).
            MensajeError = ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }

    /// <summary>El usuario eligió otro perfil en el selector.</summary>
    public async Task ElegirPerfilAsync(PerfilResumen perfil)
    {
        _perfilElegido.Elegir(perfil);
        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            await CargarPerfilAsync();
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    private void CerrarAvisos()
    {
        CantidadAvisos = 0;
        Avisos.Clear();
    }

    /// <summary>"+ Asignar": abre la pantalla para poner o sacar pastillas de la cajita seleccionada (solo el titular).</summary>
    [RelayCommand]
    private async Task AsignarAsync()
    {
        if (!PuedeEditar || Dibujado is null || CasilleroSeleccionado is null)
            return;

        await Shell.Current.GoToAsync("asignar", new ShellNavigationQueryParameters
        {
            [AsignarCasilleroVistaModelo.ParametroPastillero] = Dibujado.Info,
            [AsignarCasilleroVistaModelo.ParametroCasillero] = Dibujado.InfoDe(CasilleroSeleccionado).Id
        });
    }

    [RelayCommand]
    private async Task VerRecetasAsync()
    {
        await Shell.Current.GoToAsync("recetas");
    }

    [RelayCommand]
    private async Task NuevaRecetaAsync()
    {
        if (EsProfesional)
            await Shell.Current.GoToAsync("nuevareceta");
    }

    /// <summary>Sin pastillero: el titular lo arma eligiendo días y momentos.</summary>
    [RelayCommand]
    private async Task ArmarPastilleroAsync()
    {
        if (!PuedeEditar || _perfilElegido.Actual is not { } perfil)
            return;

        await Shell.Current.GoToAsync("modelo", new ShellNavigationQueryParameters
        {
            [ModeloPastilleroVistaModelo.ParametroPerfil] = perfil.Id
        });
    }

    [RelayCommand(CanExecute = nameof(PuedeAcercar))]
    private void Acercar() => Zoom = NivelesDeZoom.First(n => n > Zoom);

    [RelayCommand(CanExecute = nameof(PuedeAlejar))]
    private void Alejar() => Zoom = NivelesDeZoom.Last(n => n < Zoom);

    private bool PuedeAcercar() => Zoom < NivelesDeZoom[^1];
    private bool PuedeAlejar() => Zoom > NivelesDeZoom[0];

    /// <summary>Cambia entre los días uno al lado del otro (como el pastillero del diseño) y uno debajo del otro.</summary>
    [RelayCommand]
    private void Girar()
    {
        Orientacion = Orientacion == OrientacionPastillero.Horizontal
            ? OrientacionPastillero.Vertical
            : OrientacionPastillero.Horizontal;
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
        _perfilElegido.Olvidar();
        Dibujado = null;
        await Shell.Current.GoToAsync("//ingresar");
    }

    // Trae el pastillero y los medicamentos del perfil elegido y arma la pantalla según lo que puede hacer.
    private async Task CargarPerfilAsync()
    {
        var perfil = _perfilElegido.Actual;
        HayVariosPerfiles = _perfilElegido.HayVarios;
        if (perfil is null)
        {
            Dibujado = null;
            return;
        }

        NombrePerfil = perfil.Nombre;
        RelacionPerfil = TextosDePerfil.Relacion(perfil);
        PuedeEditar = perfil.PuedeEditarPastillero;
        EsProfesional = perfil.PuedeEmitirRecetas;

        // Un pastillero por perfil en la v1 (decisión del equipo, 19/10): se muestra el primero.
        var pastilleros = await _pastilleros.ListarAsync(perfil.Id);
        var medicamentos = await _medicamentos.ListarAsync(perfil.Id);

        Dibujado = pastilleros.Count > 0 ? new PastilleroDibujado(pastilleros[0]) : null;

        Pastillas.Clear();
        foreach (var medicamento in medicamentos.Where(m => !m.EstaDeBaja))
            Pastillas.Add(new MedicamentoResumen(medicamento));

        ActualizarProximaToma();
        CasilleroSeleccionado = ElegirCasilleroInicial();
        OnPropertyChanged(nameof(HayPastillas));
        OnPropertyChanged(nameof(TituloSinPastillero));
        OnPropertyChanged(nameof(MuestraBandeja));
    }

    // Los avisos son para quien cuida a alguien: si la cuenta no es cuidadora de ningún perfil, no se piden.
    private async Task CargarAvisosAsync()
    {
        Avisos.Clear();
        CantidadAvisos = 0;
        if (!_perfilElegido.Todos.Any(p => p.Vinculo == TipoVinculo.Cuidador))
            return;

        var avisos = await _historial.ObtenerAvisosAsync();
        foreach (var aviso in avisos.OrderByDescending(a => a.Toma.FechaHoraProgramada))
        {
            var toma = aviso.Toma;
            Avisos.Add($"{aviso.NombrePerfil} · {toma.NombreMedicamento} · {TextosDeToma.HoraLocal(toma.FechaHoraProgramada)} · {TextosDeToma.Estado(toma.Estado)}");
        }

        CantidadAvisos = avisos.Count;
        TituloAvisos = avisos.Count == 1 ? "1 toma sin responder o no tomada" : $"{avisos.Count} tomas sin responder o no tomadas";

        // Quedan resaltados en esta pantalla hasta que se cierran, pero la próxima vez solo aparecen los nuevos.
        _historial.MarcarAvisosComoVistos();
    }

    // Lo generan los atributos [ObservableProperty]: se llama cada vez que cambia el casillero seleccionado.
    partial void OnCasilleroSeleccionadoChanged(Casillero? value)
    {
        MedicamentosDelCasillero.Clear();

        if (value is null || Dibujado is null)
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
            MedicamentosDelCasillero.Add(new MedicamentoResumen(Dibujado.InfoDe(medicamento)));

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

    private void ActualizarProximaToma()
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
            ProximaTomaEtiqueta = "Próxima toma";
            ProximaTomaValor = casillerosDeHoy.Count == 0 ? "Hoy no hay medicamentos" : "No quedan tomas hoy";
            return;
        }

        // Con un solo medicamento se muestra su nombre; con varios, cuántos son.
        string que = proximo.Medicamentos.Count == 1
            ? proximo.Medicamentos[0].Nombre
            : $"{proximo.Medicamentos.Count} medicamentos";
        ProximaTomaEtiqueta = $"Próxima toma · {TextosPastillero.NombreMomento(proximo.Momento.Parte)}";
        ProximaTomaValor = $"{TextosPastillero.Hora(proximo.Momento.HoraConfigurada)} · {que}";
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
}
