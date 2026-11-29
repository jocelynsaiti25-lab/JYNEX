using EtbotFarma.Sdk.Internos;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Clientes;

public sealed class BitacoraCliente
{
    private readonly TransporteHttp transporte;

    internal BitacoraCliente(TransporteHttp transporte) => this.transporte = transporte;

    public Task<PaginaBitacora> ConsultarMovimientosAsync(
        FiltroBitacora? filtro = null,
        CancellationToken cancelacion = default)
    {
        var f = filtro ?? new FiltroBitacora();
        return transporte.ObtenerAsync<PaginaBitacora>(
            ConsultaUrl.Armar(
                "api/bitacora/movimientos",
                ("desde", ConsultaUrl.Fecha(f.Desde)),
                ("hasta", ConsultaUrl.Fecha(f.Hasta)),
                ("idUsuario", ConsultaUrl.Numero(f.IdUsuario)),
                ("idMedicamento", ConsultaUrl.Numero(f.IdMedicamento)),
                ("tipo", f.Tipo),
                ("pagina", ConsultaUrl.Numero(f.Pagina)),
                ("tamanoPagina", ConsultaUrl.Numero(f.TamanoPagina))),
            cancelacion);
    }

    public Task<IReadOnlyList<MedicamentoBitacora>> ListarMedicamentosAsync(
        CancellationToken cancelacion = default) =>
        transporte.ObtenerAsync<IReadOnlyList<MedicamentoBitacora>>("api/bitacora/medicamentos", cancelacion);

    public Task<ArchivoDescargado> ExportarMovimientosAsync(
        FiltroBitacora? filtro = null,
        CancellationToken cancelacion = default)
    {
        var f = filtro ?? new FiltroBitacora();
        return transporte.DescargarAsync(
            ConsultaUrl.Armar(
                "api/bitacora/movimientos/exportacion",
                ("desde", ConsultaUrl.Fecha(f.Desde)),
                ("hasta", ConsultaUrl.Fecha(f.Hasta)),
                ("idUsuario", ConsultaUrl.Numero(f.IdUsuario)),
                ("idMedicamento", ConsultaUrl.Numero(f.IdMedicamento)),
                ("tipo", f.Tipo)),
            cancelacion);
    }
}
