using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.App.VistasModelo;

/// <summary>
/// El modelo del pastillero: 7 días o 1, de 1 a 4 momentos con su hora y el diseño. Sirve para armarlo
/// (sin <see cref="ParametroPastillero"/>) o para cambiarlo. Muestra una vista previa que se redibuja con cada
/// cambio. Al guardar un pastillero existente se mandan solo los cambios, uno por uno, como los recibe la API.
/// También elige cómo se organiza: como lo arma Llero o parecido al pastillero físico (forma, filas y columnas).
/// Dónde va cada cajita en ese caso lo decide la API; acá solo se controla que entren todas.
/// </summary>
public partial class ModeloPastilleroVistaModelo : ObservableObject, IQueryAttributable
{
    public const string ParametroPerfil = "perfil";
    public const string ParametroPastillero = "pastillero";

    // Horas sugeridas al prender un momento (el usuario las cambia).
    private static readonly Dictionary<ParteDelDia, TimeOnly> HorasSugeridas = new()
    {
        [ParteDelDia.Manana] = new TimeOnly(8, 0),
        [ParteDelDia.Mediodia] = new TimeOnly(13, 0),
        [ParteDelDia.Tarde] = new TimeOnly(17, 0),
        [ParteDelDia.Noche] = new TimeOnly(21, 0)
    };

    private readonly IServicioPastilleros _pastilleros;
    private readonly PerfilElegido _perfilElegido;
    private Guid _perfilId;
    private PastilleroInfo? _actual;

    // Evita que, en un pastillero cuadrado, igualar filas y columnas vuelva a disparar el mismo cambio.
    private bool _igualandoLados;

    [ObservableProperty] private string _titulo = "Armar el pastillero";
    [ObservableProperty] private string _nombre = "Mi pastillero";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    private bool _esNuevo = true;

    [ObservableProperty] private Pastillero? _vistaPrevia;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaOcupado))]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    // Medidas del pastillero físico (solo si se quiere que se parezca al propio)
    [ObservableProperty] private int _filas = 2;
    [ObservableProperty] private int _columnas = 7;

    public ListaDeOpciones<ModalidadPastillero> Modalidades { get; }
    public ListaDeOpciones<DisenoPastillero> Disenos { get; }
    public ListaDeOpciones<TipoDistribucionPastillero> Organizaciones { get; }
    public ListaDeOpciones<FormaPastillero> Formas { get; }
    public ObservableCollection<FilaMomento> Momentos { get; } = new();

    public bool EsEdicion => !EsNuevo;
    public bool NoEstaOcupado => !EstaOcupado;
    public bool HayError => MensajeError.Length > 0;

    public bool EsPersonalizada => Organizaciones.Elegida?.Valor == TipoDistribucionPastillero.Personalizada;
    public bool EsGenerada => !EsPersonalizada;
    public bool EsCuadrada => Formas.Elegida?.Valor == FormaPastillero.Cuadrada;

    public string ExplicacionOrganizacion => EsPersonalizada
        ? "Contanos cómo es tu pastillero y Llero ubica cada cajita en su lugar."
        : "Llero arma las cajitas según los días y los momentos que elijas.";

    // Cuentas de capacidad: semanal necesita 7 cajitas por momento; diario, una por momento.
    public int CasillerosNecesarios =>
        Momentos.Count(m => m.Activo) * (Modalidades.Elegida?.Valor == ModalidadPastillero.Diario ? 1 : 7);
    public int Capacidad => Filas * Columnas;
    public int LugaresLibres => Math.Max(0, Capacidad - CasillerosNecesarios);
    public bool AlcanzaLaCapacidad => Capacidad >= CasillerosNecesarios;
    public bool LadosValidos => !EsCuadrada || Filas == Columnas;
    public bool DistribucionValida => AlcanzaLaCapacidad && LadosValidos;
    public bool HayProblemaDeDistribucion => EsPersonalizada && !DistribucionValida;

    public string TextoCapacidad => $"{Capacidad} {(Capacidad == 1 ? "lugar" : "lugares")} ({Filas} × {Columnas})";
    public string TextoNecesarios
    {
        get
        {
            int momentos = Momentos.Count(m => m.Activo);
            string detalle = Modalidades.Elegida?.Valor == ModalidadPastillero.Diario
                ? $"{momentos} {(momentos == 1 ? "momento" : "momentos")}"
                : $"7 días × {momentos} {(momentos == 1 ? "momento" : "momentos")}";
            return $"{CasillerosNecesarios} ({detalle})";
        }
    }
    public string TextoLibres => LugaresLibres.ToString();

    public string ProblemaDeDistribucion
    {
        get
        {
            if (!LadosValidos)
                return "Un pastillero cuadrado tiene la misma cantidad de filas que de columnas.";
            if (!AlcanzaLaCapacidad)
            {
                int faltan = CasillerosNecesarios - Capacidad;
                return $"No entran todas las cajitas: faltan {faltan} {(faltan == 1 ? "lugar" : "lugares")}. "
                    + "Sumá filas o columnas, o usá menos momentos.";
            }
            return string.Empty;
        }
    }

    /// <summary>Al editar, si cambia la organización, se aclara que no se pierde nada.</summary>
    public bool CambiaLaDistribucion
    {
        get
        {
            if (_actual is null)
                return false;

            var guardada = _actual.Distribucion;
            var tipoGuardado = guardada?.Tipo ?? TipoDistribucionPastillero.Generada;
            if (EsGenerada)
                return tipoGuardado != TipoDistribucionPastillero.Generada;

            return tipoGuardado != TipoDistribucionPastillero.Personalizada
                || guardada!.Filas != Filas || guardada.Columnas != Columnas || guardada.Forma != Formas.Elegida!.Valor;
        }
    }

    public ModeloPastilleroVistaModelo(IServicioPastilleros pastilleros, PerfilElegido perfilElegido)
    {
        _pastilleros = pastilleros;
        _perfilElegido = perfilElegido;

        Modalidades = new ListaDeOpciones<ModalidadPastillero>(unaSola: true, new[]
        {
            new OpcionDe<ModalidadPastillero>(ModalidadPastillero.Semanal, "7 días · semanal", seleccionada: true),
            new OpcionDe<ModalidadPastillero>(ModalidadPastillero.Diario, "1 día · diario")
        });
        Disenos = new ListaDeOpciones<DisenoPastillero>(unaSola: true, new[]
        {
            new OpcionDe<DisenoPastillero>(DisenoPastillero.RectangularIconos, "Pastillas dibujadas", seleccionada: true),
            new OpcionDe<DisenoPastillero>(DisenoPastillero.Tiras, "En tiras"),
            new OpcionDe<DisenoPastillero>(DisenoPastillero.RectangularTexto, "Con nombres")
        });
        Organizaciones = new ListaDeOpciones<TipoDistribucionPastillero>(unaSola: true, new[]
        {
            new OpcionDe<TipoDistribucionPastillero>(TipoDistribucionPastillero.Generada, "Que Llero lo organice (recomendado)", seleccionada: true),
            new OpcionDe<TipoDistribucionPastillero>(TipoDistribucionPastillero.Personalizada, "Quiero que se parezca al mío")
        });
        Formas = new ListaDeOpciones<FormaPastillero>(unaSola: true, new[]
        {
            new OpcionDe<FormaPastillero>(FormaPastillero.Rectangular, "Rectangular", seleccionada: true),
            new OpcionDe<FormaPastillero>(FormaPastillero.Cuadrada, "Cuadrada")
        });

        // Eventos SeleccionCambiada de cada grupo de chips: cada cambio actualiza la vista previa y las cuentas.
        Modalidades.SeleccionCambiada += (_, _) => ActualizarVistaPrevia();
        Disenos.SeleccionCambiada += (_, _) => ActualizarVistaPrevia();
        Organizaciones.SeleccionCambiada += (_, _) => ActualizarDistribucion();
        Formas.SeleccionCambiada += (_, _) => AlCambiarForma();

        foreach (var parte in Enum.GetValues<ParteDelDia>())
        {
            bool activoPorDefecto = parte is ParteDelDia.Manana or ParteDelDia.Noche;
            var fila = new FilaMomento(parte, activoPorDefecto, HorasSugeridas[parte]);
            fila.PropertyChanged += AlCambiarMomento;
            Momentos.Add(fila);
        }

        ActualizarVistaPrevia();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ParametroPerfil, out var perfil) && perfil is Guid perfilId)
        {
            _perfilId = perfilId;
            Nombre = _perfilElegido.Actual?.Id == perfilId && _perfilElegido.Actual.EsPropio is false
                ? $"Pastillero de {_perfilElegido.Actual.Nombre}"
                : "Mi pastillero";
        }

        if (query.TryGetValue(ParametroPastillero, out var pastillero) && pastillero is PastilleroInfo info)
            Mostrar(info);
    }

    private void Mostrar(PastilleroInfo info)
    {
        _actual = info;
        _perfilId = info.PerfilId;
        EsNuevo = false;
        Titulo = "Modelo del pastillero";
        Nombre = info.Nombre;
        Modalidades.Elegir(info.Modalidad);
        Disenos.Elegir(info.Diseno);
        foreach (var fila in Momentos)
        {
            var momento = info.Momentos.FirstOrDefault(m => m.Parte == fila.Parte);
            fila.Activo = momento is not null;
            fila.Hora = (momento?.HoraConfigurada ?? HorasSugeridas[fila.Parte]).ToTimeSpan();
        }

        if (info.Distribucion is { Tipo: TipoDistribucionPastillero.Personalizada } distribucion)
        {
            Formas.Elegir(distribucion.Forma);
            Filas = distribucion.Filas;
            Columnas = distribucion.Columnas;
        }

        Organizaciones.Elegir(info.Distribucion?.Tipo ?? TipoDistribucionPastillero.Generada);
        ActualizarVistaPrevia();
    }

    // Si la grilla personalizada no alcanza, Guardar queda deshabilitado y la pantalla explica por qué.
    private bool PuedeGuardar() => NoEstaOcupado && !HayProblemaDeDistribucion;

    [RelayCommand(CanExecute = nameof(PuedeGuardar))]
    private async Task GuardarAsync()
    {
        MensajeError = string.Empty;
        var activos = Momentos.Where(m => m.Activo).ToList();
        if (activos.Count == 0)
        {
            MensajeError = "Elegí al menos un momento del día.";
            return;
        }

        if (EsNuevo && string.IsNullOrWhiteSpace(Nombre))
        {
            MensajeError = "Ponele un nombre al pastillero.";
            return;
        }

        EstaOcupado = true;
        try
        {
            if (EsNuevo)
            {
                var horas = activos.ToDictionary(m => m.Parte, m => m.HoraElegida);
                await _pastilleros.CrearAsync(_perfilId, new DatosCreacionPastillero(
                    Nombre.Trim(), Disenos.Elegida!.Valor, Modalidades.Elegida!.Valor, horas,
                    EsPersonalizada ? DistribucionElegida() : null));
            }
            else
            {
                await GuardarCambiosAsync();
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (ErrorDeApiException ex)
        {
            // Por ejemplo: para cambiar los días o sacar un momento, el pastillero tiene que estar vacío.
            MensajeError = ex.Message;
            if (_actual is not null)
                Mostrar(_actual);
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    // Manda solo lo que cambió. Primero agrega momentos y después saca, así nunca queda sin ninguno.
    // Cada respuesta trae el pastillero actualizado: si algo falla, la pantalla vuelve a mostrar lo que quedó guardado.
    // La distribución personalizada tiene que tener lugar para todas las cajitas en cada paso (la API lo controla):
    // por eso se vuelve a la generada antes que nada, y las medidas nuevas se mandan antes si ya entran todas
    // las cajitas que hay ahora, o al final si las medidas nuevas son más chicas.
    private async Task GuardarCambiosAsync()
    {
        var pastilleroId = _actual!.Id;
        bool cambiaDistribucion = CambiaLaDistribucion;
        bool personalizarAntes = EsPersonalizada && Capacidad >= _actual.Casilleros.Count;

        if (cambiaDistribucion && EsGenerada)
            _actual = await _pastilleros.UsarDistribucionGeneradaAsync(_perfilId, pastilleroId);
        else if (cambiaDistribucion && personalizarAntes)
            _actual = await _pastilleros.PersonalizarDistribucionAsync(_perfilId, pastilleroId, DistribucionElegida());

        if (Disenos.Elegida!.Valor != _actual.Diseno)
            _actual = await _pastilleros.CambiarDisenoAsync(_perfilId, pastilleroId, Disenos.Elegida.Valor);

        foreach (var fila in Momentos.Where(f => f.Activo))
        {
            var guardado = _actual.Momentos.FirstOrDefault(m => m.Parte == fila.Parte);
            if (guardado is null)
                _actual = await _pastilleros.AgregarMomentoAsync(_perfilId, pastilleroId, fila.Parte, fila.HoraElegida);
            else if (guardado.HoraConfigurada != fila.HoraElegida)
                _actual = await _pastilleros.CambiarHoraAsync(_perfilId, pastilleroId, fila.Parte, fila.HoraElegida);
        }

        foreach (var fila in Momentos.Where(f => !f.Activo && _actual.Momentos.Any(m => m.Parte == f.Parte)))
            _actual = await _pastilleros.QuitarMomentoAsync(_perfilId, pastilleroId, fila.Parte);

        if (Modalidades.Elegida!.Valor != _actual.Modalidad)
            _actual = await _pastilleros.CambiarModalidadAsync(_perfilId, pastilleroId, Modalidades.Elegida.Valor);

        if (cambiaDistribucion && EsPersonalizada && !personalizarAntes)
            _actual = await _pastilleros.PersonalizarDistribucionAsync(_perfilId, pastilleroId, DistribucionElegida());
    }

    private DatosDistribucionPersonalizada DistribucionElegida() => new(Formas.Elegida!.Valor, Filas, Columnas);

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    // Botones − y + de filas y columnas: se usan en lugar de un Stepper para que tengan 44 dp y el número se vea grande.
    [RelayCommand(CanExecute = nameof(PuedeSumarFila))]
    private void SumarFila() => Filas++;

    [RelayCommand(CanExecute = nameof(PuedeRestarFila))]
    private void RestarFila() => Filas--;

    [RelayCommand(CanExecute = nameof(PuedeSumarColumna))]
    private void SumarColumna() => Columnas++;

    [RelayCommand(CanExecute = nameof(PuedeRestarColumna))]
    private void RestarColumna() => Columnas--;

    private bool PuedeSumarFila() => Filas < Pastillero.MaximaDimension;
    private bool PuedeRestarFila() => Filas > Pastillero.MinimaDimension;
    private bool PuedeSumarColumna() => Columnas < Pastillero.MaximaDimension;
    private bool PuedeRestarColumna() => Columnas > Pastillero.MinimaDimension;

    // Métodos parciales que generan los [ObservableProperty]: en un cuadrado, cambiar un lado cambia el otro.
    partial void OnFilasChanged(int value)
    {
        if (EsCuadrada && !_igualandoLados)
        {
            _igualandoLados = true;
            Columnas = value;
            _igualandoLados = false;
        }

        ActualizarDistribucion();
    }

    partial void OnColumnasChanged(int value)
    {
        if (EsCuadrada && !_igualandoLados)
        {
            _igualandoLados = true;
            Filas = value;
            _igualandoLados = false;
        }

        ActualizarDistribucion();
    }

    // Al pasar a cuadrado, las columnas toman el valor de las filas.
    private void AlCambiarForma()
    {
        if (EsCuadrada)
            Columnas = Filas;
        ActualizarDistribucion();
    }

    private void AlCambiarMomento(object? sender, PropertyChangedEventArgs e) => ActualizarVistaPrevia();

    // Arma un pastillero del dominio solo para dibujarlo. Si los datos no alcanzan (por ejemplo, ningún momento),
    // el dominio lanza DatoInvalidoException y la vista previa queda vacía.
    private void ActualizarVistaPrevia()
    {
        try
        {
            var horas = Momentos.Where(m => m.Activo).ToDictionary(m => m.Parte, m => m.HoraElegida);
            var perfil = _perfilId == Guid.Empty ? Guid.NewGuid() : _perfilId;
            VistaPrevia = new Pastillero(perfil, "Vista previa",
                Disenos.Elegida?.Valor ?? DisenoPastillero.RectangularIconos,
                Modalidades.Elegida?.Valor ?? ModalidadPastillero.Semanal,
                horas);
        }
        catch (DatoInvalidoException)
        {
            VistaPrevia = null;
        }

        ActualizarDistribucion();
    }

    // Las propiedades calculadas no se enteran solas de los cambios: se avisa a la pantalla que las vuelva a leer.
    private void ActualizarDistribucion()
    {
        foreach (var propiedad in new[]
        {
            nameof(EsPersonalizada), nameof(EsGenerada), nameof(EsCuadrada), nameof(ExplicacionOrganizacion),
            nameof(CasillerosNecesarios), nameof(Capacidad), nameof(LugaresLibres), nameof(AlcanzaLaCapacidad),
            nameof(LadosValidos), nameof(DistribucionValida), nameof(HayProblemaDeDistribucion), nameof(ProblemaDeDistribucion),
            nameof(TextoCapacidad), nameof(TextoNecesarios), nameof(TextoLibres), nameof(CambiaLaDistribucion)
        })
        {
            OnPropertyChanged(propiedad);
        }

        GuardarCommand.NotifyCanExecuteChanged();
        SumarFilaCommand.NotifyCanExecuteChanged();
        RestarFilaCommand.NotifyCanExecuteChanged();
        SumarColumnaCommand.NotifyCanExecuteChanged();
        RestarColumnaCommand.NotifyCanExecuteChanged();
    }
}
