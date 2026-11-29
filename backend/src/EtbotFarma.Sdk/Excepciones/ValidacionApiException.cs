using System.Net;

namespace EtbotFarma.Sdk.Excepciones;

public sealed class ValidacionApiException(
    HttpStatusCode codigoEstado,
    string? titulo,
    string mensaje,
    string cuerpoRespuesta,
    IReadOnlyList<string> errores)
    : EtbotFarmaException(codigoEstado, titulo, mensaje, cuerpoRespuesta)
{
    public IReadOnlyList<string> Errores { get; } = errores;
}
