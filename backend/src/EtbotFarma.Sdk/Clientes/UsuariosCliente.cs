using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class UsuariosCliente
{
    private readonly TransporteHttp transporte;

    internal UsuariosCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<UsuarioCreado> CrearAsync(
        CrearUsuarioRequest solicitud,
        CancellationToken cancelacion = default)
    {
        Validar.Solicitud(solicitud, nameof(solicitud));
        return transporte.EnviarAsync<UsuarioCreado>(HttpMethod.Post, "api/usuarios", solicitud, cancelacion);
    }

    public Task<IReadOnlyList<UsuarioRegistrado>> ListarAsync(
        string? busqueda = null,
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<UsuarioRegistrado>>(
            ConsultaUrl.Armar("api/usuarios", ("busqueda", busqueda)),
            cancelacion);

    public Task<CuentaUsuario> ObtenerAsync(int idUsuario, CancellationToken cancelacion = default)
    {
        Validar.Id(idUsuario, nameof(idUsuario));
        return transporte.ObtenerAsync<CuentaUsuario>($"api/usuarios/{idUsuario}", cancelacion);
    }

    public Task<ContraseniaReasignada> ReasignarContraseniaAsync(
        int idUsuario,
        string nuevaContrasenia,
        string confirmarContrasenia,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idUsuario, nameof(idUsuario));
        return transporte.EnviarAsync<ContraseniaReasignada>(
            HttpMethod.Put,
            $"api/usuarios/{idUsuario}/contrasenia",
            new { nuevaContrasenia, confirmarContrasenia },
            cancelacion);
    }

    public Task<UsuarioEliminado> EliminarAsync(int idUsuario, CancellationToken cancelacion = default)
    {
        Validar.Id(idUsuario, nameof(idUsuario));
        return transporte.EnviarAsync<UsuarioEliminado>(HttpMethod.Delete, $"api/usuarios/{idUsuario}", null, cancelacion);
    }
}
