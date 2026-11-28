using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EtbotFarma.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace EtbotFarma.Api.IntegrationTests.Historias.EliminacionMedicamentosLotes;

[Trait("Category", "Integracion")]
public class EliminacionMedicamentosLotesEndpointsTests(ApiConMySql api) : IClassFixture<ApiConMySql>
{
    private static readonly string ContraseniaAdmin =
        Environment.GetEnvironmentVariable("AdministradorInicial__Contrasenia") ?? "Prueba123!";

    private const string Contrasenia = "Farmacia#2026";
    private const string Motivo = "Producto retirado por el proveedor";

    private static string Unico() => Guid.NewGuid().ToString("N")[..8];

    private static string Fecha(int meses) =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(meses).ToString("yyyy-MM-dd");

    private async Task<string> IniciarSesionAsync(string nombreUsuario, string contrasenia)
    {
        var respuesta = await api.CrearCliente().PostAsJsonAsync("/api/sesiones/iniciar", new { nombreUsuario, contrasenia });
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

    private async Task<string> CrearEmpleadoYEntrarAsync(string admin)
    {
        var nombreUsuario = $"elimina.mc.{Unico()}";
        var respuesta = await EnviarAsync(HttpMethod.Post, "/api/usuarios", admin, new
        {
            nombre = "Rosa",
            apellidos = "Ibarra",
            nombreUsuario,
            correo = $"{nombreUsuario}@etbotfarma.com",
            telefono = "5512345678",
            contrasenia = Contrasenia,
            idRol = 2
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return await IniciarSesionAsync(nombreUsuario, Contrasenia);
    }

    private async Task<(int IdMedicamento, int IdLote)> CrearMedicamentoAsync(string cookie, int cantidadInicial)
    {
        var respuesta = await EnviarAsync(HttpMethod.Post, "/api/medicamentos", cookie, new
        {
            nombreComercial = $"Elimina {Unico()}",
            nombreSustancia = "Sustancia de prueba",
            presentacion = "Tabletas",
            concentracion = "500 mg",
            esControlado = false,
            numeroLote = "L-A",
            fechaCaducidad = Fecha(12),
            cantidadInicial = cantidadInicial.ToString()
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var idMedicamento = json.GetProperty("idMedicamento").GetInt32();
        var idLote = Convert.ToInt32(await ConsultarAsync(
            "SELECT id_lote FROM lote WHERE id_medicamento = @id AND numero_lote = 'L-A';", idMedicamento));
        return (idMedicamento, idLote);
    }

    private async Task<int> AgregarLoteAsync(string cookie, int idMedicamento, string numeroLote, int cantidad)
    {
        var respuesta = await EnviarAsync(HttpMethod.Post, "/api/entradas-lote", cookie, new
        {
            idMedicamento,
            numeroLote,
            fechaCaducidad = Fecha(24),
            cantidad = cantidad.ToString()
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("idLote").GetInt32();
    }

    private async Task<string> ConsultarAsync(string sql, int id)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var conexion = scope.ServiceProvider.GetRequiredService<ConexionMySql>();
        await using var comando = await conexion.CrearComandoAsync(sql, CancellationToken.None);
        comando.Parameters.AddWithValue("@id", id);
        return Convert.ToString(await comando.ExecuteScalarAsync()) ?? string.Empty;
    }

    private async Task EjecutarAsync(string sql, int id)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var conexion = scope.ServiceProvider.GetRequiredService<ConexionMySql>();
        await using (var comando = await conexion.CrearComandoAsync(sql, CancellationToken.None))
        {
            comando.Parameters.AddWithValue("@id", id);
            await comando.ExecuteNonQueryAsync();
        }
        await conexion.GuardarCambiosAsync(CancellationToken.None);
    }

    private Task<HttpResponseMessage> EliminarLoteAsync(int idLote, string? cookie, string? motivo = Motivo)
        => EnviarAsync(HttpMethod.Post, $"/api/inventario/lotes/{idLote}/eliminacion", cookie, new { motivo });

    private Task<HttpResponseMessage> EliminarMedicamentoAsync(int idMedicamento, string? cookie, string? motivo = Motivo)
        => EnviarAsync(HttpMethod.Post, $"/api/inventario/medicamentos/{idMedicamento}/eliminacion", cookie, new { motivo });

    private async Task<List<JsonElement>> InventarioDeAsync(string cookie, int idMedicamento)
    {
        var respuesta = await EnviarAsync(HttpMethod.Get, "/api/inventario", cookie);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return json.EnumerateArray().Where(i => i.GetProperty("idMedicamento").GetInt32() == idMedicamento).ToList();
    }

    private async Task<JsonElement> BajasEnBitacoraAsync(string admin, int idMedicamento)
    {
        var respuesta = await EnviarAsync(HttpMethod.Get,
            $"/api/bitacora/movimientos?idMedicamento={idMedicamento}&tipo=BAJA&pagina=1&tamanoPagina=20", admin);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<HttpResponseMessage> ResumenAsync(int idMedicamento, string? cookie)
        => EnviarAsync(HttpMethod.Get, $"/api/inventario/medicamentos/{idMedicamento}/resumen-eliminacion", cookie);

    [Fact]
    public async Task El_resumen_cuenta_los_lotes_activos_incluso_sin_existencias_y_coincide_con_lo_que_se_elimina()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, _) = await CrearMedicamentoAsync(admin, 10);
        var idLoteB = await AgregarLoteAsync(admin, idMedicamento, "L-B", 5);
        var idLoteC = await AgregarLoteAsync(admin, idMedicamento, "L-C", 3);
        var idLoteD = await AgregarLoteAsync(admin, idMedicamento, "L-D", 2);
        await EjecutarAsync("UPDATE lote SET stock = 0 WHERE id_lote = @id;", idLoteC);
        await EjecutarAsync("UPDATE lote SET fecha_caducidad = '2000-01-01' WHERE id_lote = @id;", idLoteB);
        await EliminarLoteAsync(idLoteD, admin);

        var respuesta = await ResumenAsync(idMedicamento, admin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var resumen = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, resumen.GetProperty("lotesActivos").GetInt32());
        Assert.Equal(15, resumen.GetProperty("unidadesTotales").GetInt32());
        Assert.Equal(1, resumen.GetProperty("lotesCaducados").GetInt32());

        var eliminacion = await EliminarMedicamentoAsync(idMedicamento, admin);
        var eliminado = await eliminacion.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(resumen.GetProperty("lotesActivos").GetInt32(), eliminado.GetProperty("lotesEliminados").GetInt32());
        Assert.Equal(resumen.GetProperty("unidadesTotales").GetInt32(), eliminado.GetProperty("unidadesDadasDeBaja").GetInt32());
        Assert.Equal("0", await ConsultarAsync("SELECT COUNT(*) FROM lote WHERE id_medicamento = @id AND activo = TRUE;", idMedicamento));
        Assert.Equal(2, (await BajasEnBitacoraAsync(admin, idMedicamento)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task El_resumen_pide_sesion_y_responde_404_y_400()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, _) = await CrearMedicamentoAsync(admin, 10);
        await EliminarMedicamentoAsync(idMedicamento, admin);

        Assert.Equal(HttpStatusCode.Unauthorized, (await ResumenAsync(1, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ResumenAsync(987654, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ResumenAsync(idMedicamento, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResumenAsync(0, admin)).StatusCode);
    }

    [Fact]
    public async Task Sin_sesion_responde_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await EliminarLoteAsync(1, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await EliminarMedicamentoAsync(1, null)).StatusCode);
    }

    [Fact]
    public async Task Un_empleado_elimina_un_lote_con_unidades_y_queda_la_baja_en_la_bitacora()
    {
        var admin = await IniciarSesionAdminAsync();
        var empleado = await CrearEmpleadoYEntrarAsync(admin);
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(empleado, 10);

        var respuesta = await EliminarLoteAsync(idLote, empleado);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10, json.GetProperty("unidadesDadasDeBaja").GetInt32());
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM lote WHERE id_lote = @id;", idLote));
        Assert.Equal("0", await ConsultarAsync("SELECT stock FROM lote WHERE id_lote = @id;", idLote));
        Assert.Equal("1", await ConsultarAsync("SELECT COUNT(*) FROM lote WHERE id_lote = @id;", idLote));

        var bajas = await BajasEnBitacoraAsync(admin, idMedicamento);
        Assert.Equal(1, bajas.GetProperty("total").GetInt32());
        var movimiento = bajas.GetProperty("movimientos")[0];
        Assert.Equal("BAJA", movimiento.GetProperty("tipo").GetString());
        Assert.Equal(Motivo, movimiento.GetProperty("motivo").GetString());
        Assert.Equal(10, movimiento.GetProperty("cantidadTotal").GetInt32());
        Assert.Equal("L-A", movimiento.GetProperty("lotes")[0].GetProperty("numeroLote").GetString());
    }

    [Fact]
    public async Task El_lote_eliminado_desaparece_del_inventario_y_los_demas_siguen()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLoteA) = await CrearMedicamentoAsync(admin, 10);
        var idLoteB = await AgregarLoteAsync(admin, idMedicamento, "L-B", 5);

        await EliminarLoteAsync(idLoteA, admin);

        var filas = await InventarioDeAsync(admin, idMedicamento);
        Assert.DoesNotContain(filas, f => f.GetProperty("idLote").ValueKind != JsonValueKind.Null && f.GetProperty("idLote").GetInt32() == idLoteA);
        Assert.Contains(filas, f => f.GetProperty("idLote").ValueKind != JsonValueKind.Null && f.GetProperty("idLote").GetInt32() == idLoteB);
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM lote WHERE id_lote = @id;", idLoteB));
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM medicamento WHERE id_medicamento = @id;", idMedicamento));
    }

    [Fact]
    public async Task Eliminar_un_lote_caducado_con_unidades_tambien_funciona()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 7);
        await EjecutarAsync("UPDATE lote SET fecha_caducidad = '2000-01-01' WHERE id_lote = @id;", idLote);

        var respuesta = await EliminarLoteAsync(idLote, admin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(1, (await BajasEnBitacoraAsync(admin, idMedicamento)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Eliminar_un_lote_sin_unidades_lo_desactiva_sin_crear_movimiento()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 10);
        var salida = await EnviarAsync(HttpMethod.Post, "/api/salidas-medicamento", admin, new { idMedicamento, cantidad = "10" });
        Assert.Equal(HttpStatusCode.Created, salida.StatusCode);

        var respuesta = await EliminarLoteAsync(idLote, admin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM lote WHERE id_lote = @id;", idLote));
        Assert.Equal(0, (await BajasEnBitacoraAsync(admin, idMedicamento)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Eliminar_un_medicamento_con_varios_lotes_registra_una_baja_con_el_detalle_de_cada_lote()
    {
        var admin = await IniciarSesionAdminAsync();
        var empleado = await CrearEmpleadoYEntrarAsync(admin);
        var (idMedicamento, idLoteA) = await CrearMedicamentoAsync(empleado, 10);
        var idLoteB = await AgregarLoteAsync(empleado, idMedicamento, "L-B", 5);

        var respuesta = await EliminarMedicamentoAsync(idMedicamento, empleado);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, json.GetProperty("lotesEliminados").GetInt32());
        Assert.Equal(15, json.GetProperty("unidadesDadasDeBaja").GetInt32());
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM medicamento WHERE id_medicamento = @id;", idMedicamento));
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM lote WHERE id_lote = @id;", idLoteA));
        Assert.Equal("0", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM lote WHERE id_lote = @id;", idLoteB));
        Assert.Equal("1", await ConsultarAsync("SELECT COUNT(*) FROM medicamento WHERE id_medicamento = @id;", idMedicamento));

        var bajas = await BajasEnBitacoraAsync(admin, idMedicamento);
        Assert.Equal(1, bajas.GetProperty("total").GetInt32());
        var movimiento = bajas.GetProperty("movimientos")[0];
        Assert.Equal(15, movimiento.GetProperty("cantidadTotal").GetInt32());
        Assert.Equal(Motivo, movimiento.GetProperty("motivo").GetString());
        Assert.Equal(2, movimiento.GetProperty("lotes").GetArrayLength());
    }

    [Fact]
    public async Task El_medicamento_eliminado_desaparece_del_inventario_y_de_la_busqueda_de_salida_y_entrada()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, _) = await CrearMedicamentoAsync(admin, 10);
        await EliminarMedicamentoAsync(idMedicamento, admin);

        Assert.Empty(await InventarioDeAsync(admin, idMedicamento));

        var salida = await EnviarAsync(HttpMethod.Get, "/api/salidas-medicamento/medicamentos?termino=Elimina", admin);
        Assert.Equal(HttpStatusCode.OK, salida.StatusCode);
        Assert.DoesNotContain($"\"idMedicamento\":{idMedicamento},", await salida.Content.ReadAsStringAsync());

        var entrada = await EnviarAsync(HttpMethod.Get, "/api/entradas-lote/medicamentos?termino=Elimina", admin);
        Assert.Equal(HttpStatusCode.OK, entrada.StatusCode);
        Assert.DoesNotContain($"\"idMedicamento\":{idMedicamento},", await entrada.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Lo_eliminado_ya_no_se_puede_usar_en_entrada_salida_ni_baja()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 10);
        await EliminarMedicamentoAsync(idMedicamento, admin);

        var entrada = await EnviarAsync(HttpMethod.Post, "/api/entradas-lote", admin, new
        {
            idMedicamento, numeroLote = "L-NUEVO", fechaCaducidad = Fecha(24), cantidad = "5"
        });
        var salida = await EnviarAsync(HttpMethod.Post, "/api/salidas-medicamento", admin, new { idMedicamento, cantidad = "1" });
        var baja = await EnviarAsync(HttpMethod.Post, $"/api/inventario/lotes/{idLote}/baja", admin,
            new { cantidadConsultada = 1, motivo = "Caducado" });

        Assert.NotEqual(HttpStatusCode.Created, entrada.StatusCode);
        Assert.True((int)entrada.StatusCode is >= 400 and < 500);
        Assert.NotEqual(HttpStatusCode.Created, salida.StatusCode);
        Assert.True((int)salida.StatusCode is >= 400 and < 500);
        Assert.Equal(HttpStatusCode.NotFound, baja.StatusCode);
    }

    [Fact]
    public async Task La_bitacora_conserva_los_movimientos_del_medicamento_eliminado()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, _) = await CrearMedicamentoAsync(admin, 10);
        await EliminarMedicamentoAsync(idMedicamento, admin);

        var respuesta = await EnviarAsync(HttpMethod.Get,
            $"/api/bitacora/movimientos?idMedicamento={idMedicamento}&pagina=1&tamanoPagina=20", admin);

        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, json.GetProperty("total").GetInt32());

        var medicamentos = await EnviarAsync(HttpMethod.Get, "/api/bitacora/medicamentos", admin);
        Assert.Contains($"\"idMedicamento\":{idMedicamento},", await medicamentos.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Eliminar_un_medicamento_sin_unidades_no_crea_movimiento()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, _) = await CrearMedicamentoAsync(admin, 10);
        await EnviarAsync(HttpMethod.Post, "/api/salidas-medicamento", admin, new { idMedicamento, cantidad = "10" });

        var respuesta = await EliminarMedicamentoAsync(idMedicamento, admin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(0, (await BajasEnBitacoraAsync(admin, idMedicamento)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Eliminar_registra_la_auditoria()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 10);
        var idLoteB = await AgregarLoteAsync(admin, idMedicamento, "L-B", 5);

        await EliminarLoteAsync(idLoteB, admin);
        await EliminarMedicamentoAsync(idMedicamento, admin);

        Assert.Equal("1", await ConsultarAsync(
            "SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR LOTE' AND tabla_afectada = 'lote' AND id_registro = @id;", idLoteB));
        Assert.Equal("1", await ConsultarAsync(
            "SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR MEDICAMENTO' AND tabla_afectada = 'medicamento' AND id_registro = @id;", idMedicamento));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task El_motivo_es_obligatorio_y_no_se_elimina_nada(string motivo)
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 10);

        var deLote = await EliminarLoteAsync(idLote, admin, motivo);
        var deMedicamento = await EliminarMedicamentoAsync(idMedicamento, admin, motivo);

        Assert.Equal(HttpStatusCode.BadRequest, deLote.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, deMedicamento.StatusCode);
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM lote WHERE id_lote = @id;", idLote));
        Assert.Equal("1", await ConsultarAsync("SELECT CAST(activo AS UNSIGNED) FROM medicamento WHERE id_medicamento = @id;", idMedicamento));
    }

    [Fact]
    public async Task Un_motivo_de_mas_de_200_caracteres_responde_400()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 10);
        var largo = new string('a', 201);

        Assert.Equal(HttpStatusCode.BadRequest, (await EliminarLoteAsync(idLote, admin, largo)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await EliminarMedicamentoAsync(idMedicamento, admin, largo)).StatusCode);
    }

    [Fact]
    public async Task Lo_que_no_existe_responde_404_y_un_id_no_valido_400()
    {
        var admin = await IniciarSesionAdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await EliminarLoteAsync(987654, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await EliminarMedicamentoAsync(987654, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await EliminarLoteAsync(0, admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await EliminarMedicamentoAsync(0, admin)).StatusCode);
    }

    [Fact]
    public async Task Eliminar_dos_veces_responde_404_la_segunda_y_no_duplica_la_baja()
    {
        var admin = await IniciarSesionAdminAsync();
        var (idMedicamento, idLote) = await CrearMedicamentoAsync(admin, 10);

        var primera = await EliminarLoteAsync(idLote, admin);
        var segunda = await EliminarLoteAsync(idLote, admin);
        var medicamentoPrimera = await EliminarMedicamentoAsync(idMedicamento, admin);
        var medicamentoSegunda = await EliminarMedicamentoAsync(idMedicamento, admin);

        Assert.Equal(HttpStatusCode.OK, primera.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, segunda.StatusCode);
        Assert.Equal(HttpStatusCode.OK, medicamentoPrimera.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, medicamentoSegunda.StatusCode);
        Assert.Equal(1, (await BajasEnBitacoraAsync(admin, idMedicamento)).GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task La_eliminacion_solo_acepta_POST(string metodo)
    {
        var admin = await IniciarSesionAdminAsync();

        var deLote = await EnviarAsync(new HttpMethod(metodo), "/api/inventario/lotes/1/eliminacion", admin);
        var deMedicamento = await EnviarAsync(new HttpMethod(metodo), "/api/inventario/medicamentos/1/eliminacion", admin);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, deLote.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, deMedicamento.StatusCode);
    }
}
