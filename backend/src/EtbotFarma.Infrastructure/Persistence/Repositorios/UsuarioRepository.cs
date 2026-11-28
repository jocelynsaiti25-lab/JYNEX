using System.Data.Common;
using EtbotFarma.Application.Common.Interfaces.Repositorios;
using EtbotFarma.Domain.Common;
using EtbotFarma.Domain.Entities;
using MySqlConnector;

namespace EtbotFarma.Infrastructure.Persistence.Repositorios;

/// <summary>
/// Consultas SQL de la tabla usuario. Solo obtiene y devuelve datos; no tiene reglas de negocio.
/// </summary>
public sealed class UsuarioRepository(ConexionMySql conexion) : IUsuarioRepository
{
    /// <summary>Columnas del usuario y de su rol, para reutilizar en otros SELECT.</summary>
    internal const string ColumnasUsuarioYRol = """
        u.id_usuario, u.nombre, u.apellidos, u.nombre_usuario, u.correo, u.contrasenia_hash,
        u.telefono, u.activo, u.fecha_registro, r.id_rol, r.nombre_rol
        """;

    public async Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken)
    {
        const string sql = $"""
            SELECT {ColumnasUsuarioYRol}
            FROM usuario u
            INNER JOIN rol r ON r.id_rol = u.id_rol
            WHERE u.nombre_usuario = @nombreUsuario
            LIMIT 1;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@nombreUsuario", nombreUsuario);

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        if (!await lector.ReadAsync(cancellationToken))
        {
            return null;   // no existe
        }

        return LeerUsuario(lector);
    }

    /// <summary>HU-03: ¿ya hay una cuenta con ese nombre de usuario?</summary>
    public Task<bool> ExisteNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken)
        => ExisteAsync("SELECT COUNT(*) FROM usuario WHERE nombre_usuario = @valor;", nombreUsuario, cancellationToken);

    /// <summary>HU-03: ¿ya hay una cuenta con ese correo? (la persona ya está registrada)</summary>
    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken)
        => ExisteAsync("SELECT COUNT(*) FROM usuario WHERE correo = @valor;", correo, cancellationToken);

    /// <summary>
    /// HU-03: guarda un usuario nuevo y devuelve su id (AUTO_INCREMENT).
    /// Queda confirmado cuando el handler llama a GuardarCambiosAsync.
    /// </summary>
    public async Task<int> AgregarAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO usuario (nombre, apellidos, nombre_usuario, correo, contrasenia_hash, telefono, id_rol, activo, fecha_registro)
            VALUES (@nombre, @apellidos, @nombreUsuario, @correo, @contraseniaHash, @telefono, @idRol, @activo, @fechaRegistro);
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@nombre", usuario.Nombre);
        comando.Parameters.AddWithValue("@apellidos", usuario.Apellidos);
        comando.Parameters.AddWithValue("@nombreUsuario", usuario.NombreUsuario);
        comando.Parameters.AddWithValue("@correo", usuario.Correo);
        comando.Parameters.AddWithValue("@contraseniaHash", usuario.ContraseniaHash);
        comando.Parameters.AddWithValue("@telefono", usuario.Telefono);
        comando.Parameters.AddWithValue("@idRol", usuario.IdRol);
        comando.Parameters.AddWithValue("@activo", usuario.Activo);
        comando.Parameters.AddWithValue("@fechaRegistro", usuario.FechaRegistro);

        try
        {
            await comando.ExecuteNonQueryAsync(cancellationToken);
            return (int)comando.LastInsertedId;   // id que MySQL le dio (AUTO_INCREMENT)
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            // Respaldo: si dos peticiones guardan al mismo tiempo, la llave UNIQUE de MySQL lo detiene
            // (HU-03: clics repetidos). Se responde 422 en lugar de un error 500.
            throw new DomainException("El nombre de usuario o el correo ya están registrados.");
        }
    }

    /// <summary>
    /// HU-04: lista las cuentas con su rol. Solo LEE (SELECT): nunca modifica datos.
    ///   - Búsqueda parcial: LIKE '%texto%' → "lopez" encuentra "mflopez" (escenario 4).
    ///   - Sin importar mayúsculas: la tabla usa utf8mb4_spanish2_ci (ci = case insensitive).
    ///   - El texto va como PARÁMETRO (nunca pegado al SQL) para evitar inyección SQL.
    /// </summary>
    public async Task<IReadOnlyList<Usuario>> ListarAsync(string? nombreUsuarioContiene, CancellationToken cancellationToken)
    {
        const string sql = $"""
            SELECT {ColumnasUsuarioYRol}
            FROM usuario u
            INNER JOIN rol r ON r.id_rol = u.id_rol
            WHERE u.activo = TRUE
              AND (@busqueda IS NULL OR u.nombre_usuario LIKE CONCAT('%', @busqueda, '%'))
            ORDER BY u.nombre, u.apellidos, u.nombre_usuario;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@busqueda", (object?)EscaparLike(nombreUsuarioContiene) ?? DBNull.Value);

        var usuarios = new List<Usuario>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            usuarios.Add(LeerUsuario(lector));
        }
        return usuarios;
    }

    /// <summary>HU-05: busca una cuenta por su id (null si no existe).</summary>
    public async Task<Usuario?> ObtenerPorIdAsync(int idUsuario, CancellationToken cancellationToken)
    {
        const string sql = $"""
            SELECT {ColumnasUsuarioYRol}
            FROM usuario u
            INNER JOIN rol r ON r.id_rol = u.id_rol
            WHERE u.id_usuario = @idUsuario
            LIMIT 1;
            """;

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idUsuario", idUsuario);

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        return await lector.ReadAsync(cancellationToken) ? LeerUsuario(lector) : null;
    }

    /// <summary>
    /// HU-05: guarda el NUEVO HASH de la contraseña (nunca la contraseña en texto).
    /// Queda confirmado cuando el handler llama a GuardarCambiosAsync.
    /// </summary>
    public async Task ActualizarContraseniaAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE usuario SET contrasenia_hash = @contraseniaHash WHERE id_usuario = @idUsuario;";

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@contraseniaHash", usuario.ContraseniaHash);
        comando.Parameters.AddWithValue("@idUsuario", usuario.Id);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> ContarAdministradoresActivosAsync(CancellationToken cancellationToken)
    {
        const string sql = "SELECT COUNT(*) FROM usuario WHERE id_rol = @idRol AND activo = TRUE;";

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idRol", Rol.Administrador);

        return Convert.ToInt32(await comando.ExecuteScalarAsync(cancellationToken));
    }

    public async Task DesactivarAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE usuario SET activo = FALSE WHERE id_usuario = @idUsuario;";

        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@idUsuario", usuario.Id);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// En LIKE, "%" y "_" son comodines. Si alguien busca "a_b" debe encontrar el texto "a_b"
    /// y no "cualquier letra entre a y b". Se les pone "\" delante para que MySQL los tome como texto.
    /// </summary>
    private static string? EscaparLike(string? texto)
        => texto?.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>Ejecuta un SELECT COUNT(*) con un solo parámetro (@valor) y dice si encontró filas.</summary>
    private async Task<bool> ExisteAsync(string sql, string valor, CancellationToken cancellationToken)
    {
        await using var comando = await conexion.CrearComandoAsync(sql, cancellationToken);
        comando.Parameters.AddWithValue("@valor", valor);

        return Convert.ToInt64(await comando.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    /// <summary>Convierte la fila actual (columnas de ColumnasUsuarioYRol) en un Usuario con su Rol.</summary>
    internal static Usuario LeerUsuario(DbDataReader lector)
    {
        var rol = Rol.Reconstruir(
            lector.GetInt32(lector.GetOrdinal("id_rol")),
            lector.GetString(lector.GetOrdinal("nombre_rol")));

        return Usuario.Reconstruir(
            id: lector.GetInt32(lector.GetOrdinal("id_usuario")),
            nombre: lector.GetString(lector.GetOrdinal("nombre")),
            apellidos: lector.GetString(lector.GetOrdinal("apellidos")),
            nombreUsuario: lector.GetString(lector.GetOrdinal("nombre_usuario")),
            correo: lector.GetString(lector.GetOrdinal("correo")),
            contraseniaHash: lector.GetString(lector.GetOrdinal("contrasenia_hash")),
            telefono: lector.GetString(lector.GetOrdinal("telefono")),
            rol: rol,
            activo: lector.GetBoolean(lector.GetOrdinal("activo")),
            fechaRegistro: lector.GetDateTime(lector.GetOrdinal("fecha_registro")));
    }
}
