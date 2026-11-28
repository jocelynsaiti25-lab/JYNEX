using EtbotFarma.Application.Common.Interfaces.Repositorios;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Infrastructure.Persistence.Repositorios;

/// <summary>
/// Consultas SQL de la tabla lote. Solo guarda y devuelve datos; sin reglas de negocio.
/// </summary>
public sealed class LoteRepository(ConexionMySql conexion) : ILoteRepository
{
    public async Task<int> AgregarAsync(Lote lote, CancellationToken cancellationToken)
    {
        // HU-06 escenarios 1, 2 y 3: guarda el lote inicial del medicamento
        const string sql = """
            INSERT INTO lote (
                id_medicamento,
                numero_lote,
                fecha_caducidad,
                stock,
                fecha_entrada
            )
            VALUES (
                @idMedicamento,
                @numeroLote,
                @fechaCaducidad,
                @stock,
                @fechaEntrada
            );
            SELECT LAST_INSERT_ID();
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idMedicamento", lote.IdMedicamento);
        comando.Parameters.AddWithValue("@numeroLote", lote.NumeroLote);
        comando.Parameters.AddWithValue("@fechaCaducidad", lote.FechaCaducidad.ToDateTime(TimeOnly.MinValue));
        comando.Parameters.AddWithValue("@stock", lote.Stock);
        comando.Parameters.AddWithValue("@fechaEntrada", lote.FechaEntrada.ToDateTime(TimeOnly.MinValue));

        var idGenerado = await comando.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(idGenerado);
    }

    public async Task<Lote?> ObtenerPorIdParaActualizarAsync(int idLote, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                id_lote,
                id_medicamento,
                numero_lote,
                fecha_caducidad,
                stock,
                fecha_entrada
            FROM lote
            WHERE id_lote = @idLote
              AND activo = TRUE
            FOR UPDATE;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idLote", idLote);

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        if (!await lector.ReadAsync(cancellationToken))
            return null;

        return Lote.Reconstruir(
            lector.GetInt32("id_lote"),
            lector.GetInt32("id_medicamento"),
            lector.GetString("numero_lote"),
            DateOnly.FromDateTime(lector.GetDateTime("fecha_caducidad")),
            lector.GetInt32("stock"),
            DateOnly.FromDateTime(lector.GetDateTime("fecha_entrada")));
    }

    public async Task<bool> ExisteNumeroLoteEnMedicamentoAsync(
        int idMedicamento,
        string numeroLote,
        CancellationToken cancellationToken)
    {
        // HU-07 escenarios 6 y 7: unicidad compuesta (id_medicamento + numero_lote)
        const string sql = """
            SELECT 1
            FROM lote
            WHERE id_medicamento = @idMedicamento
              AND LOWER(TRIM(numero_lote)) = LOWER(@numeroLote)
            LIMIT 1;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idMedicamento", idMedicamento);
        comando.Parameters.AddWithValue("@numeroLote", numeroLote.Trim());

        var resultado = await comando.ExecuteScalarAsync(cancellationToken);
        return resultado is not null;
    }

    public async Task<IReadOnlyList<Lote>> ObtenerPorMedicamentosAsync(
        IReadOnlyCollection<int> idsMedicamento,
        CancellationToken cancellationToken)
    {
        if (idsMedicamento.Count == 0)
            return [];

        var parametros = idsMedicamento.Select((_, i) => $"@id{i}").ToList();
        var sql = $"""
            SELECT
                id_lote,
                id_medicamento,
                numero_lote,
                fecha_caducidad,
                stock,
                fecha_entrada
            FROM lote
            WHERE activo = TRUE
              AND id_medicamento IN ({string.Join(", ", parametros)})
            ORDER BY fecha_caducidad ASC;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        var indice = 0;
        foreach (var id in idsMedicamento)
        {
            comando.Parameters.AddWithValue(parametros[indice++], id);
        }

        var lotes = new List<Lote>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            lotes.Add(Lote.Reconstruir(
                lector.GetInt32("id_lote"),
                lector.GetInt32("id_medicamento"),
                lector.GetString("numero_lote"),
                DateOnly.FromDateTime(lector.GetDateTime("fecha_caducidad")),
                lector.GetInt32("stock"),
                DateOnly.FromDateTime(lector.GetDateTime("fecha_entrada"))));
        }

        return lotes;
    }

    public async Task<IReadOnlyList<Lote>> ObtenerPorMedicamentoParaActualizarAsync(
        int idMedicamento,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                id_lote,
                id_medicamento,
                numero_lote,
                fecha_caducidad,
                stock,
                fecha_entrada
            FROM lote
            WHERE id_medicamento = @idMedicamento
              AND activo = TRUE
            ORDER BY fecha_caducidad ASC, id_lote ASC
            FOR UPDATE;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idMedicamento", idMedicamento);

        var lotes = new List<Lote>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            lotes.Add(Lote.Reconstruir(
                lector.GetInt32("id_lote"),
                lector.GetInt32("id_medicamento"),
                lector.GetString("numero_lote"),
                DateOnly.FromDateTime(lector.GetDateTime("fecha_caducidad")),
                lector.GetInt32("stock"),
                DateOnly.FromDateTime(lector.GetDateTime("fecha_entrada"))));
        }

        return lotes;
    }

    public async Task<IReadOnlyList<Lote>> ObtenerTodosOrdenadosPorCaducidadAsync(CancellationToken cancellationToken)
    {
        // HU-08 escenario 4: ordenados por fecha_caducidad ascendente
        const string sql = """
            SELECT
                id_lote,
                id_medicamento,
                numero_lote,
                fecha_caducidad,
                stock,
                fecha_entrada
            FROM lote
            WHERE activo = TRUE
            ORDER BY fecha_caducidad ASC, id_lote ASC;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        var lotes = new List<Lote>();

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            lotes.Add(Lote.Reconstruir(
                lector.GetInt32("id_lote"),
                lector.GetInt32("id_medicamento"),
                lector.GetString("numero_lote"),
                DateOnly.FromDateTime(lector.GetDateTime("fecha_caducidad")),
                lector.GetInt32("stock"),
                DateOnly.FromDateTime(lector.GetDateTime("fecha_entrada"))));
        }

        return lotes;
    }

    public async Task<bool> DescontarStockAsync(int idLote, int cantidad, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE lote
            SET stock = stock - @cantidad
            WHERE id_lote = @idLote
              AND stock >= @cantidad;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idLote", idLote);
        comando.Parameters.AddWithValue("@cantidad", cantidad);

        var filasAfectadas = await comando.ExecuteNonQueryAsync(cancellationToken);
        return filasAfectadas == 1;
    }

    public async Task DesactivarAsync(int idLote, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE lote SET activo = FALSE WHERE id_lote = @idLote;";

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idLote", idLote);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DesactivarDeMedicamentoAsync(int idMedicamento, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE lote SET activo = FALSE WHERE id_medicamento = @idMedicamento;";

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idMedicamento", idMedicamento);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }
}
