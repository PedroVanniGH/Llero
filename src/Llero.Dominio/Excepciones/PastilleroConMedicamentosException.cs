namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando se intenta cambiar la forma de un pastillero (momentos o modalidad)
/// mientras tiene medicamentos cargados en sus casilleros.
/// </summary>
public class PastilleroConMedicamentosException : DominioException
{
    public PastilleroConMedicamentosException()
        : base("Para cambiar la forma del pastillero primero sacá los medicamentos de los casilleros.")
    {
    }
}
