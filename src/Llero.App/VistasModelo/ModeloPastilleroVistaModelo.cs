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

    public ListaDeOpciones<ModalidadPastillero> Modalidades { get; }
    public ListaDeOpciones<DisenoPastillero> Disenos { get; }
    public ObservableCollection<FilaMomento> Momentos { get; } = new();

    public bool EsEdicion => !EsNuevo;
    public bool NoEstaOcupado => !EstaOcupado;
    public bool HayError => MensajeError.Length > 0;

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
        Modalidades.SeleccionCambiada += (_, _) => ActualizarVistaPrevia();
        Disenos.SeleccionCambiada += (_, _) => ActualizarVistaPrevia();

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

        ActualizarVistaPrevia();
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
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
                    Nombre.Trim(), Disenos.Elegida!.Valor, Modalidades.Elegida!.Valor, horas));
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
    private async Task GuardarCambiosAsync()
    {
        var pastilleroId = _actual!.Id;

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
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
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
    }
}
