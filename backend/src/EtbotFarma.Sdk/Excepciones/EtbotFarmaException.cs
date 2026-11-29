using System.Net;

namespace EtbotFarma.Sdk.Excepciones;

public class EtbotFarmaException(HttpStatusCode codigoEstado, string? titulo, string mensaje, string cuerpoRespuesta)
    : Exception(mensaje)
{
    public HttpStatusCode CodigoEstado { get; } = codigoEstado;

    public string? Titulo { get; } = titulo;

    public string CuerpoRespuesta { get; } = cuerpoRespuesta;
}
