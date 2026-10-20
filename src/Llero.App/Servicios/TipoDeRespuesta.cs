namespace Llero.App.Servicios;

/// <summary>Qué endpoint de la API corresponde a una respuesta guardada en la cola.</summary>
public enum TipoDeRespuesta
{
    /// <summary>POST tomas/{id}/respuesta (No tomada o Pospuesta).</summary>
    Respuesta,

    /// <summary>POST tomas/{id}/toma-tardia (Tomada con su hora real).</summary>
    TomaTardia,

    /// <summary>POST tomas/{id}/correccion (desde el historial).</summary>
    Correccion
}
