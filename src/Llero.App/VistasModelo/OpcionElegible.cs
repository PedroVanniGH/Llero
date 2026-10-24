using CommunityToolkit.Mvvm.ComponentModel;

namespace Llero.App.VistasModelo;

/// <summary>
/// Una opción que se muestra como chip (un día, una forma, un rol...). Esta clase no conoce el tipo del valor
/// para que las plantillas de XAML puedan enlazarse a ella; el valor está en <see cref="OpcionDe{T}"/>.
/// </summary>
public abstract class OpcionElegible : ObservableObject
{
    private bool _seleccionada;

    /// <summary>Lo que dice el chip. Siempre hay texto: la opción elegida no se distingue solo por el color.</summary>
    public string Texto { get; }

    public bool Seleccionada
    {
        get => _seleccionada;
        set => SetProperty(ref _seleccionada, value);
    }

    protected OpcionElegible(string texto, bool seleccionada)
    {
        Texto = texto;
        _seleccionada = seleccionada;
    }
}
