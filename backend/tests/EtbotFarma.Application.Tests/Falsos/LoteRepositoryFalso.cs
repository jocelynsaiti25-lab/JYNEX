using EtbotFarma.Application.Common.Interfaces.Repositorios;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.Tests.Falsos;

public sealed class LoteRepositoryFalso : ILoteRepository
{
    public List<Lote> Lotes { get; } = [];
    public List<(int IdLote, int Cantidad)> Descuentos { get; } = [];
    public bool SimularDescuentoSinFilas { get; init; }

    public Task<int> AgregarAsync(Lote lote, CancellationToken cancellationToken)
    {
        var id = Lotes.Count + 1;
        lote.AsignarId(id);
        Lotes.Add(lote);
        return Task.FromResult(id);
    }

    public Task<Lote?> ObtenerPorIdParaActualizarAsync(int idLote, CancellationToken cancellationToken)
        => Task.FromResult(Lotes.FirstOrDefault(l => l.Id == idLote && l.Activo) is { } lote ? Copiar(lote) : null);

    public Task<bool> ExisteNumeroLoteEnMedicamentoAsync(
        int idMedicamento, string numeroLote, CancellationToken cancellationToken)
        => Task.FromResult(Lotes.Any(l =>
            l.IdMedicamento == idMedicamento
            && l.NumeroLote.Equals(numeroLote.Trim(), StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<Lote>> ObtenerPorMedicamentosAsync(
        IReadOnlyCollection<int> idsMedicamento, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Lote>>(Lotes.Where(l => l.Activo && idsMedicamento.Contains(l.IdMedicamento)).ToList());

    public Task<IReadOnlyList<Lote>> ObtenerPorMedicamentoParaActualizarAsync(
        int idMedicamento, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Lote>>(
            Lotes.Where(l => l.Activo && l.IdMedicamento == idMedicamento)
                .OrderBy(l => l.FechaCaducidad)
                .ThenBy(l => l.Id)
                .Select(Copiar)
                .ToList());

    public Task<IReadOnlyList<Lote>> ObtenerTodosOrdenadosPorCaducidadAsync(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Lote>>(Lotes.Where(l => l.Activo).OrderBy(l => l.FechaCaducidad).ToList());

    public Task<bool> DescontarStockAsync(int idLote, int cantidad, CancellationToken cancellationToken)
    {
        var indice = Lotes.FindIndex(l => l.Id == idLote);

        if (SimularDescuentoSinFilas || cantidad <= 0 || indice < 0 || Lotes[indice].Stock < cantidad)
            return Task.FromResult(false);

        var lote = Lotes[indice];
        Lotes[indice] = Lote.Reconstruir(
            lote.Id, lote.IdMedicamento, lote.NumeroLote, lote.FechaCaducidad, lote.Stock - cantidad, lote.FechaEntrada, lote.Activo);
        Descuentos.Add((idLote, cantidad));
        return Task.FromResult(true);
    }

    public List<int> Desactivados { get; } = [];

    public Task DesactivarAsync(int idLote, CancellationToken cancellationToken)
    {
        var indice = Lotes.FindIndex(l => l.Id == idLote);
        if (indice >= 0)
        {
            var lote = Lotes[indice];
            Lotes[indice] = Lote.Reconstruir(
                lote.Id, lote.IdMedicamento, lote.NumeroLote, lote.FechaCaducidad, lote.Stock, lote.FechaEntrada, activo: false);
            Desactivados.Add(idLote);
        }

        return Task.CompletedTask;
    }

    public Task DesactivarDeMedicamentoAsync(int idMedicamento, CancellationToken cancellationToken)
    {
        foreach (var lote in Lotes.Where(l => l.IdMedicamento == idMedicamento).ToList())
        {
            DesactivarAsync(lote.Id, cancellationToken);
        }

        return Task.CompletedTask;
    }

    private static Lote Copiar(Lote lote) =>
        Lote.Reconstruir(lote.Id, lote.IdMedicamento, lote.NumeroLote, lote.FechaCaducidad, lote.Stock, lote.FechaEntrada, lote.Activo);
}
