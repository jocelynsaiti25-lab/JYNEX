using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EtbotFarma.Sdk.Excepciones;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Internos;

internal sealed class TransporteHttp(HttpClient http)
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    public async Task<T> ObtenerAsync<T>(string ruta, CancellationToken cancelacion)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        return await EnviarConRespuestaAsync<T>(peticion, cancelacion);
    }

    public async Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo, CancellationToken cancelacion)
    {
        using var peticion = Crear(metodo, ruta, cuerpo);
        return await EnviarConRespuestaAsync<T>(peticion, cancelacion);
    }

    public async Task EnviarSinRespuestaAsync(HttpMethod metodo, string ruta, object? cuerpo, CancellationToken cancelacion)
    {
        using var peticion = Crear(metodo, ruta, cuerpo);
        using var respuesta = await http.SendAsync(peticion, cancelacion);
        await VerificarAsync(respuesta, cancelacion);
    }

    public async Task<ArchivoDescargado> DescargarAsync(string ruta, CancellationToken cancelacion)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        using var respuesta = await http.SendAsync(peticion, cancelacion);
        await VerificarAsync(respuesta, cancelacion);

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var disposicion = respuesta.Content.Headers.ContentDisposition;
        var nombre = (disposicion?.FileNameStar ?? disposicion?.FileName)?.Trim('"') ?? "archivo";
        var tipo = respuesta.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

        return new ArchivoDescargado(nombre, tipo, contenido);
    }

    private static HttpRequestMessage Crear(HttpMethod metodo, string ruta, object? cuerpo)
    {
        var peticion = new HttpRequestMessage(metodo, ruta);
        if (cuerpo is not null)
        {
            peticion.Content = JsonContent.Create(cuerpo, cuerpo.GetType(), null, OpcionesJson);
        }

        return peticion;
    }

    private async Task<T> EnviarConRespuestaAsync<T>(HttpRequestMessage peticion, CancellationToken cancelacion)
    {
        using var respuesta = await http.SendAsync(peticion, cancelacion);
        await VerificarAsync(respuesta, cancelacion);

        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancelacion);
        if (string.IsNullOrWhiteSpace(cuerpo))
        {
            throw new InvalidOperationException("La API respondió sin contenido.");
        }

        return JsonSerializer.Deserialize<T>(cuerpo, OpcionesJson)
            ?? throw new InvalidOperationException("No se pudo interpretar la respuesta de la API.");
    }

    private static async Task VerificarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.IsSuccessStatusCode)
        {
            return;
        }

        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancelacion);
        throw CrearExcepcion(respuesta.StatusCode, cuerpo);
    }

    internal static EtbotFarmaException CrearExcepcion(HttpStatusCode codigo, string cuerpo)
    {
        string? titulo = null;
        string? detalle = null;
        var errores = new List<string>();

        try
        {
            using var documento = JsonDocument.Parse(cuerpo);
            var raiz = documento.RootElement;
            if (raiz.ValueKind == JsonValueKind.Object)
            {
                titulo = LeerTexto(raiz, "title");
                detalle = LeerTexto(raiz, "detail");
                if (raiz.TryGetProperty("errores", out var lista) && lista.ValueKind == JsonValueKind.Array)
                {
                    foreach (var elemento in lista.EnumerateArray())
                    {
                        if (elemento.ValueKind == JsonValueKind.String)
                        {
                            errores.Add(elemento.GetString()!);
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
        }

        var mensaje = detalle ?? titulo ?? $"La API respondió {(int)codigo}.";

        return codigo switch
        {
            HttpStatusCode.BadRequest => new ValidacionApiException(codigo, titulo, mensaje, cuerpo, errores),
            HttpStatusCode.Unauthorized => new SesionNoValidaException(codigo, titulo, mensaje, cuerpo),
            HttpStatusCode.Forbidden => new AccesoDenegadoApiException(codigo, titulo, mensaje, cuerpo),
            HttpStatusCode.NotFound => new RecursoNoEncontradoException(codigo, titulo, mensaje, cuerpo),
            HttpStatusCode.UnprocessableEntity => new ReglaDeNegocioException(codigo, titulo, mensaje, cuerpo),
            _ => new ErrorDelServidorException(codigo, titulo, mensaje, cuerpo)
        };
    }

    private static string? LeerTexto(JsonElement objeto, string propiedad) =>
        objeto.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.String
            ? valor.GetString()
            : null;
}
