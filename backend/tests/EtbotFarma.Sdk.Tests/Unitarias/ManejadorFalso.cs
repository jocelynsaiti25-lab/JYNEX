using System.Net;
using System.Text;

namespace EtbotFarma.Sdk.Tests.Unitarias;

internal sealed class ManejadorFalso(Func<HttpRequestMessage, string?, HttpResponseMessage> responder) : HttpMessageHandler
{
    public HttpMethod? UltimoMetodo { get; private set; }

    public string? UltimaRuta { get; private set; }

    public string? UltimoCuerpo { get; private set; }

    public static ManejadorFalso Json(HttpStatusCode codigo, string json) =>
        new((_, _) => new HttpResponseMessage(codigo)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    public EtbotFarmaCliente CrearCliente() =>
        new(new HttpClient(this) { BaseAddress = new Uri("https://localhost/") });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage peticion,
        CancellationToken cancelacion)
    {
        UltimoMetodo = peticion.Method;
        UltimaRuta = peticion.RequestUri!.PathAndQuery;
        UltimoCuerpo = peticion.Content is null ? null : await peticion.Content.ReadAsStringAsync(cancelacion);
        return responder(peticion, UltimoCuerpo);
    }
}
