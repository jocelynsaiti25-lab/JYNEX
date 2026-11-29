using System.Globalization;

namespace EtbotFarma.Sdk.Internos;

internal static class ConsultaUrl
{
    public static string Armar(string ruta, params (string Nombre, string? Valor)[] parametros)
    {
        var partes = parametros
            .Where(p => !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p => $"{p.Nombre}={Uri.EscapeDataString(p.Valor!)}")
            .ToList();

        return partes.Count == 0 ? ruta : $"{ruta}?{string.Join("&", partes)}";
    }

    public static string? Fecha(DateOnly? fecha) =>
        fecha?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string? Numero(int? numero) =>
        numero?.ToString(CultureInfo.InvariantCulture);
}
