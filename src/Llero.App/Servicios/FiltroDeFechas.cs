namespace Llero.App.Servicios;

/// <summary>Arma el filtro de fechas de la URL que entienden los endpoints de tomas e historial.</summary>
public static class FiltroDeFechas
{
    /// <summary>Por ejemplo "?desde=2026-10-05&amp;hasta=2026-10-07", solo con las fechas que vienen.</summary>
    public static string Armar(DateOnly? desde, DateOnly? hasta)
    {
        var partes = new List<string>();
        if (desde is not null)
            partes.Add($"desde={desde.Value:yyyy-MM-dd}");
        if (hasta is not null)
            partes.Add($"hasta={hasta.Value:yyyy-MM-dd}");

        return partes.Count == 0 ? string.Empty : "?" + string.Join("&", partes);
    }
}
