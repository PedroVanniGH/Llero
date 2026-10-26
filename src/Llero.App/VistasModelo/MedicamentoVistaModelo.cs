using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Formulario de una pastilla: nueva (sin <see cref="ParametroMedicamento"/>) o para editar. Valida lo básico
/// para avisar enseguida (campos vacíos o números mal escritos); las reglas de fondo las aplica la API y su
/// mensaje se muestra tal cual. Si el medicamento lo indicó un profesional, el nombre, la dosis, las
/// indicaciones y el horario no se pueden cambiar (hace falta una receta nueva).
/// </summary>
public partial class MedicamentoVistaModelo : ObservableObject, IQueryAttributable
{
    public const string ParametroPerfil = "perfil";
    public const string ParametroMedicamento = "medicamento";

    private readonly IServicioMedicamentos _medicamentos;
    private Guid _perfilId;
    private MedicamentoInfo? _original;

    [ObservableProperty] private string _titulo = "Nueva pastilla";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    private bool _esNuevo = true;

    [ObservableProperty] private string _nombre = string.Empty;
    [ObservableProperty] private string _dosis = string.Empty;
    [ObservableProperty] private string _indicaciones = string.Empty;
    [ObservableProperty] private string _umbral = "5";
    [ObservableProperty] private string _stockInicial = "0";
    [ObservableProperty] private string _cantidadACargar = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoStock))]
    private int _stockActual;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeCambiarIndicacion))]
    private bool _bloqueadoPorProfesional;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NotaHorario))]
    private bool _esCadaXHoras;

    [ObservableProperty] private string _intervaloHoras = "8";
    [ObservableProperty] private string _tomasPorJornada = "3";
    [ObservableProperty] private DateTime _fechaInicio = DateTime.Today;
    [ObservableProperty] private bool _tieneFechaFin;
    [ObservableProperty] private DateTime _fechaFin = DateTime.Today.AddDays(7);

    [ObservableProperty] private Medicamento _vistaPrevia;
    [ObservableProperty] private string _textoHorarioBloqueado = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaOcupado))]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand), nameof(CargarStockCommand), nameof(DejarDeTomarlaCommand))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayMensaje))]
    private string _mensaje = string.Empty;

    public ListaDeOpciones<bool> TiposDeHorario { get; }
    public ListaDeOpciones<DayOfWeek> Dias { get; }
    public ListaDeOpciones<FormaMedicamento> Formas { get; }
    public ListaDeOpciones<string> Colores { get; }

    public bool EsEdicion => !EsNuevo;
    public bool PuedeCambiarIndicacion => !BloqueadoPorProfesional;
    public bool NoEstaOcupado => !EstaOcupado;
    public bool HayError => MensajeError.Length > 0;
    public bool HayMensaje => Mensaje.Length > 0;
    public string TextoStock => $"Stock actual: {StockActual}";

    public string NotaHorario => EsCadaXHoras
        ? "La primera toma es a la hora del momento de la cajita donde la cargues. Si una toma la hacés más tarde, las siguientes se acomodan desde la hora real."
        : "Suena a la hora del momento de cada cajita donde la cargues (mañana, mediodía, tarde o noche).";

    public MedicamentoVistaModelo(IServicioMedicamentos medicamentos)
    {
        _medicamentos = medicamentos;

        TiposDeHorario = new ListaDeOpciones<bool>(unaSola: true, new[]
        {
            new OpcionDe<bool>(false, "A hora fija", seleccionada: true),
            new OpcionDe<bool>(true, "Cada X horas")
        });
        TiposDeHorario.SeleccionCambiada += (_, _) => EsCadaXHoras = TiposDeHorario.Elegida?.Valor == true;

        Dias = new ListaDeOpciones<DayOfWeek>(unaSola: false,
            TextosDeMedicamento.SemanaDesdeLunes.Select(d => new OpcionDe<DayOfWeek>(d, TextosPastillero.AbreviaturaDia(d), seleccionada: true)));

        var colorInicial = OpcionColor.Paleta[0].Codigo;
        Colores = new ListaDeOpciones<string>(unaSola: true, OpcionColor.Paleta.Select(c => new OpcionColor(c.Codigo, c.Nombre)));
        Colores.Elegir(colorInicial);
        Colores.SeleccionCambiada += (_, _) => ActualizarDibujos();

        Formas = new ListaDeOpciones<FormaMedicamento>(unaSola: true, new[]
        {
            FormaMedicamento.Redonda, FormaMedicamento.Ovalada, FormaMedicamento.Oblonga, FormaMedicamento.Capsula, FormaMedicamento.Otra
        }.Select(f => new OpcionForma(f, colorInicial)));
        Formas.Elegir(FormaMedicamento.Redonda);
        Formas.SeleccionCambiada += (_, _) => ActualizarDibujos();

        _vistaPrevia = MedicamentoParaDibujar.Muestra(colorInicial, FormaMedicamento.Redonda);
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ParametroPerfil, out var perfil) && perfil is Guid perfilId)
            _perfilId = perfilId;

        if (query.TryGetValue(ParametroMedicamento, out var medicamento) && medicamento is Guid medicamentoId)
            _ = CargarAsync(medicamentoId);
    }

    private async Task CargarAsync(Guid medicamentoId)
    {
        EsNuevo = false;
        Titulo = "Editar pastilla";
        EstaOcupado = true;
        try
        {
            var info = await _medicamentos.ObtenerAsync(_perfilId, medicamentoId);
            MostrarMedicamento(info);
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

    private void MostrarMedicamento(MedicamentoInfo info)
    {
        _original = info;
        Nombre = info.Nombre;
        Dosis = info.Dosis;
        Indicaciones = info.Indicaciones;
        Umbral = info.UmbralReposicion.ToString();
        StockActual = info.Stock;
        BloqueadoPorProfesional = info.FueIndicadoPorProfesional;

        TiposDeHorario.Elegir(info.IntervaloHoras is not null);
        IntervaloHoras = info.IntervaloHoras?.ToString() ?? "8";
        TomasPorJornada = info.TomasPorJornada?.ToString() ?? "3";
        Dias.Elegir(info.DiasDeLaSemana);
        FechaInicio = info.FechaInicio.ToDateTime(TimeOnly.MinValue);
        TieneFechaFin = info.FechaFin is not null;
        FechaFin = (info.FechaFin ?? info.FechaInicio.AddDays(7)).ToDateTime(TimeOnly.MinValue);
        TextoHorarioBloqueado = $"{TextosDeMedicamento.Horario(info.IntervaloHoras, info.TomasPorJornada)}\n{TextosDeMedicamento.Dias(info.DiasDeLaSemana)}\n{TextosDeMedicamento.Fechas(info.FechaInicio, info.FechaFin)}";

        // Si el color guardado no está en la paleta del diseño, se suma como opción para no perderlo.
        if (!Colores.Any(c => string.Equals(c.Valor, info.Color, StringComparison.OrdinalIgnoreCase)))
            Colores.Add(new OpcionColor(info.Color, "Actual"));
        Colores.Elegir(Colores.First(c => string.Equals(c.Valor, info.Color, StringComparison.OrdinalIgnoreCase)).Valor);
        Formas.Elegir(info.Forma);
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task GuardarAsync()
    {
        MensajeError = string.Empty;
        if (!LeerFormulario(out var umbral, out var stock, out var intervalo, out var tomas))
            return;

        var color = Colores.Elegida!.Valor;
        var forma = Formas.Elegida!.Valor;
        var dias = Dias.Elegidas;
        var inicio = DateOnly.FromDateTime(FechaInicio);
        DateOnly? fin = TieneFechaFin ? DateOnly.FromDateTime(FechaFin) : null;

        EstaOcupado = true;
        try
        {
            if (EsNuevo)
            {
                await _medicamentos.CrearAsync(_perfilId, new DatosCreacionMedicamento(
                    Nombre.Trim(), Dosis.Trim(), color, forma, intervalo, tomas, dias, inicio, fin, stock, umbral, Textos(Indicaciones)));
            }
            else
            {
                await GuardarCambiosAsync(color, forma, umbral, intervalo, tomas, dias, inicio, fin);
            }

            // No se bloquea (una receta crea el medicamento con stock 0 y el stock baja solo al tomarla),
            // pero si ya está en el aviso de reposición o por debajo, se avisa en el momento.
            int stockGuardado = EsNuevo ? stock : StockActual;
            if (stockGuardado <= umbral)
                await Shell.Current.DisplayAlertAsync("Te conviene reponer",
                    $"Tenés {stockGuardado} y pediste que te avisemos cuando queden {umbral} o menos. "
                    + "Cuando compres, sumalas con \"Cargar stock\".", "Entendido");

            await Shell.Current.GoToAsync("..");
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

    // Editar son dos pedidos: los datos (nombre, dosis, color...) y, si cambió, la programación (horario y días).
    private async Task GuardarCambiosAsync(string color, FormaMedicamento forma, int umbral, int? intervalo, int? tomas,
        IReadOnlyList<DayOfWeek> dias, DateOnly inicio, DateOnly? fin)
    {
        var original = _original!;

        // Si lo indicó un profesional, el nombre, la dosis y las indicaciones se mandan como estaban.
        var datos = BloqueadoPorProfesional
            ? new DatosModificacionMedicamento(original.Nombre, original.Dosis, color, forma, umbral, original.Indicaciones)
            : new DatosModificacionMedicamento(Nombre.Trim(), Dosis.Trim(), color, forma, umbral, Textos(Indicaciones));
        await _medicamentos.ModificarAsync(_perfilId, original.Id, datos);

        bool cambioElHorario = original.IntervaloHoras != intervalo
            || original.TomasPorJornada != tomas
            || !original.DiasDeLaSemana.ToHashSet().SetEquals(dias)
            || original.FechaInicio != inicio
            || original.FechaFin != fin;

        if (!BloqueadoPorProfesional && cambioElHorario)
            await _medicamentos.ModificarProgramacionAsync(_perfilId, original.Id, new DatosProgramacionMedicamento(intervalo, tomas, dias, inicio, fin));
    }

    /// <summary>Suma unidades al stock (por ejemplo, al comprar una caja nueva). El stock no se escribe a mano.</summary>
    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task CargarStockAsync()
    {
        MensajeError = Mensaje = string.Empty;
        if (_original is null)
            return;

        if (!int.TryParse(CantidadACargar, out var cantidad) || cantidad <= 0)
        {
            MensajeError = "Escribí cuántas unidades querés sumar (un número mayor que cero).";
            return;
        }

        EstaOcupado = true;
        try
        {
            var actualizado = await _medicamentos.CargarStockAsync(_perfilId, _original.Id, cantidad);
            _original = actualizado;
            StockActual = actualizado.Stock;
            CantidadACargar = string.Empty;
            Mensaje = $"Listo: sumaste {cantidad}. Ahora tenés {actualizado.Stock}.";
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
    private async Task DejarDeTomarlaAsync()
    {
        if (_original is null)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            $"¿Dejar de tomar {_original.Nombre}?",
            "Deja de sonar y sale del pastillero. Su historial se conserva.",
            "Dejar de tomarla", "Cancelar");
        if (!confirma)
            return;

        EstaOcupado = true;
        try
        {
            await _medicamentos.BorrarAsync(_perfilId, _original.Id);
            await Shell.Current.GoToAsync("..");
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
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    // Lee y valida lo que se escribió. Devuelve false (con el mensaje) si falta algo o un número está mal escrito.
    private bool LeerFormulario(out int umbral, out int stock, out int? intervalo, out int? tomas)
    {
        umbral = stock = 0;
        intervalo = tomas = null;

        if (string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Dosis))
            return Rechazar("Completá el nombre y la dosis.");

        if (!int.TryParse(Umbral, out umbral) || umbral < 0)
            return Rechazar("En \"Avisarme cuando queden\" escribí un número (0 o más).");

        if (EsNuevo && (!int.TryParse(StockInicial, out stock) || stock < 0))
            return Rechazar("En \"Stock\" escribí cuántas unidades tenés (0 o más).");

        if (EsCadaXHoras)
        {
            if (!int.TryParse(IntervaloHoras, out var horas) || !int.TryParse(TomasPorJornada, out var veces))
                return Rechazar("Escribí cada cuántas horas y cuántas veces por día.");
            intervalo = horas;
            tomas = veces;
        }

        if (Dias.Elegidas.Count == 0)
            return Rechazar("Elegí al menos un día.");

        return true;
    }

    private bool Rechazar(string mensaje)
    {
        MensajeError = mensaje;
        return false;
    }

    private static string? Textos(string texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    // La vista previa y los chips de forma se pintan del color elegido.
    private void ActualizarDibujos()
    {
        var color = Colores.Elegida?.Valor ?? OpcionColor.Paleta[0].Codigo;
        foreach (var opcion in Formas.OfType<OpcionForma>())
            opcion.Pintar(color);

        VistaPrevia = MedicamentoParaDibujar.Muestra(color, Formas.Elegida?.Valor ?? FormaMedicamento.Redonda);
    }
}
