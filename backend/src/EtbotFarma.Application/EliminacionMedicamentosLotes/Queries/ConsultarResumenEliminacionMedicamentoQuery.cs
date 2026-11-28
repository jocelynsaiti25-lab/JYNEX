using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Queries;

public sealed record ConsultarResumenEliminacionMedicamentoQuery(int IdMedicamento)
    : IQuery<ResumenEliminacionMedicamentoDto>;
