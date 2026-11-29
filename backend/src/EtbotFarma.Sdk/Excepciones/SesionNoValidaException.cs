using System.Net;

namespace EtbotFarma.Sdk.Excepciones;

public sealed class SesionNoValidaException(HttpStatusCode codigoEstado, string? titulo, string mensaje, string cuerpoRespuesta)
    : EtbotFarmaException(codigoEstado, titulo, mensaje, cuerpoRespuesta);
