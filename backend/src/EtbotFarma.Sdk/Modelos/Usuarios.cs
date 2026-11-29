namespace EtbotFarma.Sdk.Modelos;

public sealed record CrearUsuarioRequest(
    string? Nombre,
    string? Apellidos,
    string? NombreUsuario,
    string? Correo,
    string? Telefono,
    string? Contrasenia,
    int? IdRol);

public sealed record UsuarioCreado(
    int IdUsuario,
    string NombreUsuario,
    string NombreCompleto,
    string Correo,
    string Rol);

public sealed record UsuarioRegistrado(
    int IdUsuario,
    string NombreCompleto,
    string NombreUsuario,
    string Correo,
    string Telefono,
    string Rol);

public sealed record CuentaUsuario(
    int IdUsuario,
    string NombreCompleto,
    string NombreUsuario,
    string Correo,
    string Rol,
    bool Activo);

public sealed record ContraseniaReasignada(
    int IdUsuario,
    string NombreUsuario,
    string NombreCompleto,
    int SesionesCerradas,
    bool EraSuPropiaCuenta);

public sealed record UsuarioEliminado(
    int IdUsuario,
    string NombreUsuario,
    string NombreCompleto,
    int SesionesCerradas);
