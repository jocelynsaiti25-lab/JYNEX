namespace EtbotFarma.Sdk.Modelos;

public sealed record ItemInventario(
    int IdMedicamento,
    int? IdLote,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    bool EsControlado,
    int StockMinimo,
    string NumeroLote,
    int Existencias,
    string? FechaCaducidad,
    string SemaforoCaducidad,
    bool EstaCaducado,
    string EstadoDisponibilidad);

public sealed record MedicamentoAgotado(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    string Etiqueta);

public sealed record ResumenEliminacionMedicamento(
    int IdMedicamento,
    string NombreMedicamento,
    int LotesActivos,
    int UnidadesTotales,
    int LotesCaducados);

public sealed record EliminacionRealizada(
    int IdMedicamento,
    string NombreMedicamento,
    int LotesEliminados,
    int UnidadesDadasDeBaja,
    string Mensaje);

public sealed record BajaLoteRealizada(
    int IdLote,
    int IdMedicamento,
    string NombreMedicamento,
    string NumeroLote,
    string FechaCaducidad,
    int CantidadRetirada,
    string Motivo,
    string Mensaje);
