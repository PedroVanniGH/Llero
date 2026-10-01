namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando se intenta descontar una unidad de un medicamento sin stock.
/// </summary>
public class StockInsuficienteException : DominioException
{
    public StockInsuficienteException(string nombreMedicamento)
        : base($"No queda stock de {nombreMedicamento}. Cargá más unidades antes de registrar la toma.")
    {
    }
}
