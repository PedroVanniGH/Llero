namespace Llero.Dominio.Entidades;

/// <summary>Posición, basada en cero, de un casillero lógico dentro de la grilla física.</summary>
public record PosicionCasillero(Guid CasilleroId, int Fila, int Columna);
