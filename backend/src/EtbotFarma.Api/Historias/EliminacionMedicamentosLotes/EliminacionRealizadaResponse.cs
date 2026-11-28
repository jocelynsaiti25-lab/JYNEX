namespace EtbotFarma.Api.Historias.EliminacionMedicamentosLotes;

public sealed record EliminacionRealizadaResponse(
    int IdMedicamento,
    string NombreMedicamento,
    int LotesEliminados,
    int UnidadesDadasDeBaja,
    string Mensaje);
