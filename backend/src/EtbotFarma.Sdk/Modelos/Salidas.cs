namespace EtbotFarma.Sdk.Modelos;

public sealed record LoteVigente(
    int IdLote,
    string NumeroLote,
    string FechaCaducidad,
    int Existencias,
    string Semaforo);

public sealed record MedicamentoParaSalida(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    bool EsControlado,
    int ExistenciasVigentes,
    bool EstaAgotado,
    IReadOnlyList<LoteVigente> Lotes);

public sealed record LotePropuesto(int IdLote, string NumeroLote, string FechaCaducidad, int Cantidad);

public sealed record PropuestaSalida(
    int IdMedicamento,
    string Medicamento,
    int CantidadTotal,
    int ExistenciasVigentes,
    IReadOnlyList<LotePropuesto> Lotes);

public sealed record RegistrarSalidaRequest(int? IdMedicamento, string? Cantidad);

public sealed record SalidaRegistrada(
    int IdMovimiento,
    int IdMedicamento,
    string Medicamento,
    int CantidadTotal,
    IReadOnlyList<LotePropuesto> Lotes,
    string Mensaje);
