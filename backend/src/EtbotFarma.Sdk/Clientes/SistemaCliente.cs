using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class SistemaCliente
{
    private readonly TransporteHttp transporte;

    internal SistemaCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<EstadoSistema> ObtenerEstadoAsync(CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<EstadoSistema>("api/sistema/estado", cancelacion);
}
