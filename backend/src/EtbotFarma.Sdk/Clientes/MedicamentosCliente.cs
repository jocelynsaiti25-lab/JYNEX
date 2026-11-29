using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class MedicamentosCliente
{
    private readonly TransporteHttp transporte;

    internal MedicamentosCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<MedicamentoRegistrado> RegistrarAsync(
        RegistrarMedicamentoRequest solicitud,
        CancellationToken cancelacion = default)
    {
        Validar.Solicitud(solicitud, nameof(solicitud));
        return transporte.EnviarAsync<MedicamentoRegistrado>(HttpMethod.Post, "api/medicamentos", solicitud, cancelacion);
    }

    public Task<MedicamentoParaEditar> ObtenerParaEditarAsync(
        int idMedicamento,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idMedicamento, nameof(idMedicamento));
        return transporte.ObtenerAsync<MedicamentoParaEditar>($"api/medicamentos/{idMedicamento}", cancelacion);
    }

    public Task<MedicamentoEditado> EditarAsync(
        int idMedicamento,
        EditarMedicamentoRequest solicitud,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idMedicamento, nameof(idMedicamento));
        Validar.Solicitud(solicitud, nameof(solicitud));
        return transporte.EnviarAsync<MedicamentoEditado>(
            HttpMethod.Put, $"api/medicamentos/{idMedicamento}", solicitud, cancelacion);
    }

    public Task<IReadOnlyList<MedicamentoStock>> ConsultarStockMinimoAsync(
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<MedicamentoStock>>("api/medicamentos/stock-minimo", cancelacion);

    public Task<StockMinimoActualizado> ActualizarStockMinimoAsync(
        int idMedicamento,
        int? nuevoStockMinimo,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idMedicamento, nameof(idMedicamento));
        return transporte.EnviarAsync<StockMinimoActualizado>(
            HttpMethod.Put, $"api/medicamentos/{idMedicamento}/stock-minimo", new { nuevoStockMinimo }, cancelacion);
    }
}
