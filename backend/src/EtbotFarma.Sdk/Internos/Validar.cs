namespace EtbotFarma.Sdk.Internos;

internal static class Validar
{
    public static void Id(int id, string nombre)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nombre, "El identificador debe ser mayor que cero.");
        }
    }

    public static void Solicitud(object? solicitud, string nombre) =>
        ArgumentNullException.ThrowIfNull(solicitud, nombre);
}
