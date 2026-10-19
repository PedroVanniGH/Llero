namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando una persona intenta vincularse a un perfil al que ya está vinculada.
/// Una persona tiene un solo vínculo por perfil: no puede ser cuidador y profesional a la vez.
/// </summary>
public class VinculoDuplicadoException : DominioException
{
    public VinculoDuplicadoException()
        : base("Ya estás vinculado a este perfil. Para cambiar de rol, primero hay que desvincularte.")
    {
    }
}
