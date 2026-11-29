using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class SalidasCliente
{
    private readonly TransporteHttp transporte;

    internal SalidasCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<IReadOnlyList<MedicamentoParaSalida>> BuscarMedicamentosAsync(
        string? termino = null,
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<MedicamentoParaSalida>>(
            ConsultaUrl.Armar("api/salidas-medicamento/medicamentos", ("termino", termino)),
            cancelacion);

    public Task<PropuestaSalida> ProponerAsync(
        int idMedicamento,
        string cantidad,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idMedicamento, nameof(idMedicamento));
        return transporte.ObtenerAsync<PropuestaSalida>(
            ConsultaUrl.Armar(
                "api/salidas-medicamento/propuesta",
                ("idMedicamento", ConsultaUrl.Numero(idMedicamento)),
                ("cantidad", cantidad)),
            cancelacion);
    }

    public Task<SalidaRegistrada> RegistrarAsync(
        RegistrarSalidaRequest solicitud,
        CancellationToken cancelacion = default)
    {
        Validar.Solicitud(solicitud, nameof(solicitud));
        return transporte.EnviarAsync<SalidaRegistrada>(
            HttpMethod.Post, "api/salidas-medicamento", solicitud, cancelacion);
    }
}
