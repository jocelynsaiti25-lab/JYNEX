using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class InventarioCliente
{
    private readonly TransporteHttp transporte;

    internal InventarioCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<IReadOnlyList<ItemInventario>> ConsultarAsync(
        string? termino = null,
        string? semaforo = null,
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<ItemInventario>>(
            ConsultaUrl.Armar("api/inventario", ("termino", termino), ("semaforo", semaforo)),
            cancelacion);

    public Task<IReadOnlyList<MedicamentoAgotado>> ConsultarAgotadosAsync(
        string? termino = null,
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<MedicamentoAgotado>>(
            ConsultaUrl.Armar("api/inventario/agotados", ("termino", termino)),
            cancelacion);

    public Task<ResumenEliminacionMedicamento> ObtenerResumenEliminacionAsync(
        int idMedicamento,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idMedicamento, nameof(idMedicamento));
        return transporte.ObtenerAsync<ResumenEliminacionMedicamento>(
            $"api/inventario/medicamentos/{idMedicamento}/resumen-eliminacion", cancelacion);
    }

    public Task<EliminacionRealizada> EliminarMedicamentoAsync(
        int idMedicamento,
        string motivo,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idMedicamento, nameof(idMedicamento));
        return transporte.EnviarAsync<EliminacionRealizada>(
            HttpMethod.Post, $"api/inventario/medicamentos/{idMedicamento}/eliminacion", new { motivo }, cancelacion);
    }

    public Task<EliminacionRealizada> EliminarLoteAsync(
        int idLote,
        string motivo,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idLote, nameof(idLote));
        return transporte.EnviarAsync<EliminacionRealizada>(
            HttpMethod.Post, $"api/inventario/lotes/{idLote}/eliminacion", new { motivo }, cancelacion);
    }

    public Task<BajaLoteRealizada> DarDeBajaLoteAsync(
        int idLote,
        int? cantidadConsultada,
        string? motivo,
        CancellationToken cancelacion = default)
    {
        Validar.Id(idLote, nameof(idLote));
        return transporte.EnviarAsync<BajaLoteRealizada>(
            HttpMethod.Post, $"api/inventario/lotes/{idLote}/baja", new { cantidadConsultada, motivo }, cancelacion);
    }
}
