using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class LotesCliente
{
    private readonly TransporteHttp transporte;

    internal LotesCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<IReadOnlyList<MedicamentoActivo>> BuscarMedicamentosActivosAsync(
        string? termino = null,
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<MedicamentoActivo>>(
            ConsultaUrl.Armar("api/entradas-lote/medicamentos", ("termino", termino)),
            cancelacion);

    public Task<EntradaLoteRegistrada> RegistrarEntradaAsync(
        RegistrarEntradaLoteRequest solicitud,
        CancellationToken cancelacion = default)
    {
        Validar.Solicitud(solicitud, nameof(solicitud));
        return transporte.EnviarAsync<EntradaLoteRegistrada>(HttpMethod.Post, "api/entradas-lote", solicitud, cancelacion);
    }
}
