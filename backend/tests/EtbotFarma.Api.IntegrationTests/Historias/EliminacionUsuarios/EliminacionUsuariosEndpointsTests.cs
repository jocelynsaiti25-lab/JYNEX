using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EtbotFarma.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace EtbotFarma.Api.IntegrationTests.Historias.EliminacionUsuarios;

[Trait("Category", "Integracion")]
public class EliminacionUsuariosEndpointsTests(ApiConMySql api) : IClassFixture<ApiConMySql>
{
    private static readonly string ContraseniaAdmin =
        Environment.GetEnvironmentVariable("AdministradorInicial__Contrasenia") ?? "Prueba123!";

    private const string Contrasenia = "Farmacia#2026";

    private static string Unico() => Guid.NewGuid().ToString("N")[..8];

    private static string Fecha(int meses) =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(meses).ToString("yyyy-MM-dd");

    private async Task<HttpResponseMessage> IniciarAsync(string nombreUsuario, string contrasenia)
        => await api.CrearCliente().PostAsJsonAsync("/api/sesiones/iniciar", new { nombreUsuario, contrasenia });

    private async Task<string> IniciarSesionAsync(string nombreUsuario, string contrasenia)
    {
        var respuesta = await IniciarAsync(nombreUsuario, contrasenia);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return respuesta.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
    }

    private Task<string> IniciarSesionAdminAsync() => IniciarSesionAsync("admin", ContraseniaAdmin);

    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string url, string? cookie, object? cuerpo = null)
    {
        var peticion = new HttpRequestMessage(metodo, url);
        if (cuerpo is not null)
        {
            peticion.Content = JsonContent.Create(cuerpo);
        }
        if (cookie is not null)
        {
            peticion.Headers.Add("Cookie", cookie);
        }
        return await api.CrearCliente().SendAsync(peticion);
    }

    private async Task<(int Id, string NombreUsuario)> CrearCuentaAsync(string admin, int idRol = 2)
    {
        var nombreUsuario = $"elimina.{Unico()}";
        var respuesta = await EnviarAsync(HttpMethod.Post, "/api/usuarios", admin, new
        {
            nombre = "Rosa",
            apellidos = "Ibarra",
            nombreUsuario,
            correo = $"{nombreUsuario}@etbotfarma.com",
            telefono = "5512345678",
            contrasenia = Contrasenia,
            idRol
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return (json.GetProperty("idUsuario").GetInt32(), nombreUsuario);
    }

    private Task<HttpResponseMessage> EliminarAsync(int idUsuario, string? cookie)
        => EnviarAsync(HttpMethod.Delete, $"/api/usuarios/{idUsuario}", cookie);

    private async Task<string> ConsultarAsync(string sql, int id)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var conexion = scope.ServiceProvider.GetRequiredService<ConexionMySql>();
        await using var comando = await conexion.CrearComandoAsync(sql, CancellationToken.None);
        comando.Parameters.AddWithValue("@id", id);
        return Convert.ToString(await comando.ExecuteScalarAsync()) ?? string.Empty;
    }

    private async Task<JsonElement> ListarUsuariosAsync(string cookie, string busqueda)
    {
        var respuesta = await EnviarAsync(HttpMethod.Get, $"/api/usuarios?busqueda={busqueda}", cookie);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Sin_sesion_responde_401_y_no_elimina()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, _) = await CrearCuentaAsync(admin);

        var respuesta = await EliminarAsync(id, null);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM usuario WHERE id_usuario = @id;", id));
    }

    [Fact]
    public async Task El_empleado_no_puede_eliminar_y_recibe_403()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idVictima, _) = await CrearCuentaAsync(admin);
        var (_, nombreEmpleado) = await CrearCuentaAsync(admin);
        var empleado = await IniciarSesionAsync(nombreEmpleado, Contrasenia);

        var respuesta = await EliminarAsync(idVictima, empleado);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM usuario WHERE id_usuario = @id;", idVictima));
    }

    [Fact]
    public async Task El_administrador_elimina_y_el_usuario_queda_inactivo_sin_borrarse()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, nombreUsuario) = await CrearCuentaAsync(admin);

        var respuesta = await EliminarAsync(id, admin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, json.GetProperty("idUsuario").GetInt32());
        Assert.Equal(nombreUsuario, json.GetProperty("nombreUsuario").GetString());
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM usuario WHERE id_usuario = @id;", id));
        Assert.Equal("1", await ConsultarAsync("SELECT COUNT(*) FROM usuario WHERE id_usuario = @id;", id));
    }

    [Fact]
    public async Task El_usuario_eliminado_desaparece_de_la_lista()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, nombreUsuario) = await CrearCuentaAsync(admin);
        var antes = (await ListarUsuariosAsync(admin, nombreUsuario)).EnumerateArray().ToList();
        Assert.Contains(antes, u => u.GetProperty("idUsuario").GetInt32() == id);

        await EliminarAsync(id, admin);

        var lista = (await ListarUsuariosAsync(admin, nombreUsuario)).EnumerateArray().ToList();
        Assert.DoesNotContain(lista, u => u.GetProperty("idUsuario").GetInt32() == id);
    }

    [Fact]
    public async Task El_usuario_eliminado_no_puede_iniciar_sesion()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, nombreUsuario) = await CrearCuentaAsync(admin);
        await EliminarAsync(id, admin);

        var respuesta = await IniciarAsync(nombreUsuario, Contrasenia);

        Assert.NotEqual(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True((int)respuesta.StatusCode is >= 400 and < 500);
    }

    [Fact]
    public async Task La_sesion_abierta_del_usuario_eliminado_se_cierra()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, nombreUsuario) = await CrearCuentaAsync(admin);
        var sesionDelEliminado = await IniciarSesionAsync(nombreUsuario, Contrasenia);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await EnviarAsync(HttpMethod.Get, "/api/usuarios", sesionDelEliminado)).StatusCode);

        await EliminarAsync(id, admin);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await EnviarAsync(HttpMethod.Get, "/api/usuarios", sesionDelEliminado)).StatusCode);
    }

    [Fact]
    public async Task Eliminar_registra_la_auditoria()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, _) = await CrearCuentaAsync(admin);

        await EliminarAsync(id, admin);

        Assert.Equal("1", await ConsultarAsync(
            "SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR USUARIO' AND tabla_afectada = 'usuario' AND id_registro = @id;", id));
    }

    [Fact]
    public async Task Los_movimientos_del_usuario_eliminado_siguen_en_la_bitacora()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idOtroAdmin, nombreOtroAdmin) = await CrearCuentaAsync(admin, idRol: 1);
        var otroAdmin = await IniciarSesionAsync(nombreOtroAdmin, Contrasenia);

        var alta = await EnviarAsync(HttpMethod.Post, "/api/medicamentos", otroAdmin, new
        {
            nombreComercial = $"Elimina {Unico()}",
            nombreSustancia = "Sustancia de prueba",
            presentacion = "Tabletas",
            concentracion = "500 mg",
            esControlado = false,
            numeroLote = "L-A",
            fechaCaducidad = Fecha(12),
            cantidadInicial = "10"
        });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var idMedicamento = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idMedicamento").GetInt32();

        var eliminado = await EliminarAsync(idOtroAdmin, admin);
        Assert.Equal(HttpStatusCode.OK, eliminado.StatusCode);

        var bitacora = await EnviarAsync(HttpMethod.Get,
            $"/api/bitacora/movimientos?idUsuario={idOtroAdmin}&idMedicamento={idMedicamento}&pagina=1&tamanoPagina=20", admin);
        Assert.Equal(HttpStatusCode.OK, bitacora.StatusCode);
        var json = await bitacora.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, json.GetProperty("total").GetInt32());
        var movimiento = json.GetProperty("movimientos")[0];
        Assert.Equal("ENTRADA", movimiento.GetProperty("tipo").GetString());
        Assert.Equal("Rosa Ibarra", movimiento.GetProperty("usuario").GetString());
    }

    [Fact]
    public async Task Un_administrador_no_puede_eliminarse_a_si_mismo()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idOtroAdmin, nombreOtroAdmin) = await CrearCuentaAsync(admin, idRol: 1);
        var otroAdmin = await IniciarSesionAsync(nombreOtroAdmin, Contrasenia);

        var respuesta = await EliminarAsync(idOtroAdmin, otroAdmin);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        Assert.Contains("No puedes eliminar tu propio usuario.", await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM usuario WHERE id_usuario = @id;", idOtroAdmin));
    }

    [Fact]
    public async Task Se_puede_eliminar_a_otro_administrador_si_queda_uno_activo()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idOtroAdmin, _) = await CrearCuentaAsync(admin, idRol: 1);

        var respuesta = await EliminarAsync(idOtroAdmin, admin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM usuario WHERE id_usuario = @id;", idOtroAdmin));
    }

    [Fact]
    public async Task Un_usuario_que_no_existe_responde_404()
    {
        var admin = await IniciarSesionAdminAsync();

        var respuesta = await EliminarAsync(987654, admin);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Eliminar_dos_veces_el_mismo_usuario_responde_404_la_segunda_vez()
    {
        var admin = await IniciarSesionAdminAsync();
        var (id, _) = await CrearCuentaAsync(admin);

        var primera = await EliminarAsync(id, admin);
        var segunda = await EliminarAsync(id, admin);

        Assert.Equal(HttpStatusCode.OK, primera.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, segunda.StatusCode);
        Assert.Equal("1", await ConsultarAsync(
            "SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR USUARIO' AND id_registro = @id;", id));
    }

    [Fact]
    public async Task Un_id_no_valido_responde_400()
    {
        var admin = await IniciarSesionAdminAsync();

        var respuesta = await EliminarAsync(0, admin);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }
}
