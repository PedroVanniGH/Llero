namespace Llero.Dominio.Excepciones;

/// <summary>
/// Base de todas las excepciones del dominio. Es abstracta porque nunca se lanza
/// directamente: siempre se lanza una excepción concreta que "es una" excepción de dominio.
/// Permite atrapar cualquier error de negocio con un solo catch.
/// </summary>
public abstract class DominioException : Exception
{
    protected DominioException(string mensaje) : base(mensaje)
    {
    }
}
