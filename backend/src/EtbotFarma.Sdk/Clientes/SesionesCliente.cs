using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class SesionesCliente
{
    private readonly TransporteHttp transporte;

    internal SesionesCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<SesionUsuario> IniciarSesionAsync(
        string nombreUsuario,
        string contrasenia,
        CancellationToken cancelacion = default) =>
        transporte.EnviarAsync<SesionUsuario>(
            HttpMethod.Post, "api/sesiones/iniciar", new { nombreUsuario, contrasenia }, cancelacion);

    public Task<SesionUsuario> ObtenerActualAsync(CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<SesionUsuario>("api/sesiones/actual", cancelacion);

    public Task CerrarSesionAsync(CancellationToken cancelacion = default) =>
        transporte.EnviarSinRespuestaAsync(HttpMethod.Post, "api/sesiones/cerrar", null, cancelacion);
}
