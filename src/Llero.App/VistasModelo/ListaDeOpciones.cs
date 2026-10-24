using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Llero.App.VistasModelo;

/// <summary>
/// Las opciones de un grupo de chips. Si es de una sola opción (por ejemplo, la forma), al elegir una se
/// desmarcan las demás y nunca queda ninguna sin elegir; si es de varias (por ejemplo, los días), cada chip
/// se marca y desmarca solo. Escucha el evento PropertyChanged de cada opción para enterarse de los toques.
/// </summary>
/// <typeparam name="T">El tipo del valor de las opciones.</typeparam>
public class ListaDeOpciones<T> : ObservableCollection<OpcionDe<T>>
{
    private readonly bool _unaSola;

    // Evita reaccionar a los cambios que hace la propia lista mientras ajusta la selección.
    private bool _ajustando;

    /// <summary>Se dispara cuando cambia lo elegido (por un toque o por <see cref="Elegir(IEnumerable{T})"/>).</summary>
    public event EventHandler? SeleccionCambiada;

    public ListaDeOpciones(bool unaSola, IEnumerable<OpcionDe<T>> opciones)
    {
        _unaSola = unaSola;
        foreach (var opcion in opciones)
            Add(opcion);
    }

    /// <summary>Los valores elegidos, en el orden de las opciones.</summary>
    public IReadOnlyList<T> Elegidas => this.Where(o => o.Seleccionada).Select(o => o.Valor).ToList();

    /// <summary>La primera opción elegida (en una lista de una sola opción, la única).</summary>
    public OpcionDe<T>? Elegida => this.FirstOrDefault(o => o.Seleccionada);

    /// <summary>Marca exactamente esos valores (por ejemplo, al abrir un medicamento para editarlo).</summary>
    public void Elegir(IEnumerable<T> valores)
    {
        var elegidos = valores.ToList();
        _ajustando = true;
        foreach (var opcion in this)
            opcion.Seleccionada = elegidos.Contains(opcion.Valor);
        _ajustando = false;

        SeleccionCambiada?.Invoke(this, EventArgs.Empty);
    }

    public void Elegir(T valor) => Elegir(new[] { valor });

    protected override void InsertItem(int index, OpcionDe<T> item)
    {
        base.InsertItem(index, item);
        item.PropertyChanged += AlCambiarOpcion;
    }

    protected override void RemoveItem(int index)
    {
        this[index].PropertyChanged -= AlCambiarOpcion;
        base.RemoveItem(index);
    }

    protected override void ClearItems()
    {
        foreach (var opcion in this)
            opcion.PropertyChanged -= AlCambiarOpcion;
        base.ClearItems();
    }

    private void AlCambiarOpcion(object? sender, PropertyChangedEventArgs e)
    {
        if (_ajustando || e.PropertyName != nameof(OpcionElegible.Seleccionada) || sender is not OpcionDe<T> opcion)
            return;

        if (_unaSola)
        {
            _ajustando = true;
            if (opcion.Seleccionada)
            {
                foreach (var otra in this.Where(o => o != opcion))
                    otra.Seleccionada = false;
            }
            else
            {
                // Tocar la que ya estaba elegida no la desmarca: en este grupo siempre hay una.
                opcion.Seleccionada = true;
            }
            _ajustando = false;
        }

        SeleccionCambiada?.Invoke(this, EventArgs.Empty);
    }
}
