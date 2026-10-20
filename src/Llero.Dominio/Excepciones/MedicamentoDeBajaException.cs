namespace Llero.Dominio.Excepciones;

public class MedicamentoDeBajaException : DominioException
{
    public MedicamentoDeBajaException() : base("El medicamento está dado de baja y ya no puede usarse en el tratamiento.")
    {
    }
}
