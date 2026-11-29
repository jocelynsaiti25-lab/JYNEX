namespace EtbotFarma.Sdk.Modelos;

public sealed record EstadoSistema(string Aplicacion, string Version, DateTimeOffset FechaServidorUtc);

public sealed record ArchivoDescargado(string NombreArchivo, string TipoContenido, byte[] Contenido);
