namespace EtbotFarma.Api.Historias.EliminacionMedicamentosLotes;

public sealed record ResumenEliminacionMedicamentoResponse(
    int IdMedicamento,
    string NombreMedicamento,
    int LotesActivos,
    int UnidadesTotales,
    int LotesCaducados);
