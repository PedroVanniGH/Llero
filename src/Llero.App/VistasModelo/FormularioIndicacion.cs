using CommunityToolkit.Mvvm.ComponentModel;
using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Un medicamento del formulario de receta: tipo, nombre, dosis, partes del día, horario (hora fija o cada X
/// horas), días, fechas e indicaciones. <see cref="IntentarArmar"/> revisa lo básico y arma el
/// DatosIndicacionReceta que se manda a la API; el resto de las reglas las aplica la API.
/// </summary>
public partial class FormularioIndicacion : ObservableObject
{
    [ObservableProperty] private int _numero;
    [ObservableProperty] private string _nombre = string.Empty;
    [ObservableProperty] private string _dosis = string.Empty;
    [ObservableProperty] private string _indicaciones = string.Empty;
    [ObservableProperty] private bool _esCadaXHoras;
    [ObservableProperty] private string _intervaloHoras = "8";
    [ObservableProperty] private string _tomasPorJornada = "3";
    [ObservableProperty] private DateTime _fechaInicio = DateTime.Today;
    [ObservableProperty] private bool _tieneFechaFin;
    [ObservableProperty] private DateTime _fechaFin = DateTime.Today.AddDays(7);

    public ListaDeOpciones<TipoMedicamento> Tipos { get; }
    public ListaDeOpciones<bool> TiposDeHorario { get; }
    public ListaDeOpciones<ParteDelDia> Partes { get; }
    public ListaDeOpciones<DayOfWeek> Dias { get; }

    public string Titulo => $"Medicamento {Numero}";

    /// <summary>Qué significan las partes del día según el horario elegido.</summary>
    public string AyudaPartes => EsCadaXHoras
        ? "Elegí una sola: la de la primera toma."
        : "Elegí una o más: suena en cada una.";

    public FormularioIndicacion(int numero)
    {
        _numero = numero;

        Tipos = new ListaDeOpciones<TipoMedicamento>(unaSola: true,
            Enum.GetValues<TipoMedicamento>().Select(t => new OpcionDe<TipoMedicamento>(t, TextosDeMedicamento.NombreTipo(t))));
        Tipos.Elegir(TipoMedicamento.Pastilla);

        TiposDeHorario = new ListaDeOpciones<bool>(unaSola: true, new[]
        {
            new OpcionDe<bool>(false, "A hora fija", seleccionada: true),
            new OpcionDe<bool>(true, "Cada X horas")
        });
        TiposDeHorario.SeleccionCambiada += (_, _) => EsCadaXHoras = TiposDeHorario.Elegida?.Valor == true;

        Partes = new ListaDeOpciones<ParteDelDia>(unaSola: false,
            Enum.GetValues<ParteDelDia>().Select(p => new OpcionDe<ParteDelDia>(p, TextosPastillero.NombreMomento(p))));

        Dias = new ListaDeOpciones<DayOfWeek>(unaSola: false,
            TextosDeMedicamento.SemanaDesdeLunes.Select(d => new OpcionDe<DayOfWeek>(d, TextosPastillero.AbreviaturaDia(d), seleccionada: true)));
    }

    partial void OnNumeroChanged(int value) => OnPropertyChanged(nameof(Titulo));

    partial void OnEsCadaXHorasChanged(bool value) => OnPropertyChanged(nameof(AyudaPartes));

    /// <summary>Arma los datos para la API. Devuelve false y el motivo si falta algo o un número está mal escrito.</summary>
    public bool IntentarArmar(out DatosIndicacionReceta? datos, out string error)
    {
        datos = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Dosis))
            return Fallar("completá el nombre y la dosis.", out error);

        var partes = Partes.Elegidas;
        if (partes.Count == 0)
            return Fallar("elegí al menos una parte del día.", out error);

        int? intervalo = null, tomas = null;
        if (EsCadaXHoras)
        {
            if (partes.Count != 1)
                return Fallar("si es cada X horas, elegí una sola parte del día (la de la primera toma).", out error);

            if (!int.TryParse(IntervaloHoras, out var horas) || !int.TryParse(TomasPorJornada, out var veces))
                return Fallar("escribí cada cuántas horas y cuántas veces por día.", out error);

            intervalo = horas;
            tomas = veces;
        }

        if (Dias.Elegidas.Count == 0)
            return Fallar("elegí al menos un día.", out error);

        datos = new DatosIndicacionReceta(
            Tipos.Elegida!.Valor, Nombre.Trim(), Dosis.Trim(), partes, intervalo, tomas, Dias.Elegidas,
            DateOnly.FromDateTime(FechaInicio), TieneFechaFin ? DateOnly.FromDateTime(FechaFin) : null,
            string.IsNullOrWhiteSpace(Indicaciones) ? null : Indicaciones.Trim());
        return true;
    }

    private bool Fallar(string motivo, out string error)
    {
        error = $"{Titulo}: {motivo}";
        return false;
    }
}
