using System.Net;
using System.Net.Http.Headers;
using EtbotFarma.Sdk.Excepciones;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Tests.Unitarias;

public class ClienteUnitariasTests
{
    [Fact]
    public async Task Iniciar_sesion_envia_json_en_camel_case_y_lee_la_respuesta()
    {
        var manejador = ManejadorFalso.Json(
            HttpStatusCode.OK,
            """{"idUsuario":1,"nombreUsuario":"admin","nombreCompleto":"Administrador General","rol":"Administrador"}""");
        var cliente = manejador.CrearCliente();

        var sesion = await cliente.Sesiones.IniciarSesionAsync("admin", "Clave#1");

        Assert.Equal(HttpMethod.Post, manejador.UltimoMetodo);
        Assert.Equal("/api/sesiones/iniciar", manejador.UltimaRuta);
        Assert.Contains("\"nombreUsuario\":\"admin\"", manejador.UltimoCuerpo);
        Assert.Contains("\"contrasenia\":\"Clave#1\"", manejador.UltimoCuerpo);
        Assert.Equal("Administrador", sesion.Rol);
        Assert.Equal(1, sesion.IdUsuario);
    }

    [Fact]
    public async Task Consultar_inventario_escapa_el_termino_y_omite_los_filtros_vacios()
    {
        var manejador = ManejadorFalso.Json(HttpStatusCode.OK, "[]");
        var cliente = manejador.CrearCliente();

        var resultado = await cliente.Inventario.ConsultarAsync(termino: "para cetamol", semaforo: " ");

        Assert.Equal("/api/inventario?termino=para%20cetamol", manejador.UltimaRuta);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task Consultar_inventario_sin_filtros_no_agrega_query()
    {
        var manejador = ManejadorFalso.Json(HttpStatusCode.OK, "[]");

        await manejador.CrearCliente().Inventario.ConsultarAsync();

        Assert.Equal("/api/inventario", manejador.UltimaRuta);
    }

    [Fact]
    public async Task Proponer_salida_arma_la_ruta_con_los_dos_parametros()
    {
        var manejador = ManejadorFalso.Json(
            HttpStatusCode.OK,
            """{"idMedicamento":7,"medicamento":"Paracetamol","cantidadTotal":10,"existenciasVigentes":50,"lotes":[{"idLote":3,"numeroLote":"L-1","fechaCaducidad":"2027-01-01","cantidad":10}]}""");

        var propuesta = await manejador.CrearCliente().Salidas.ProponerAsync(7, "10");

        Assert.Equal("/api/salidas-medicamento/propuesta?idMedicamento=7&cantidad=10", manejador.UltimaRuta);
        Assert.Equal(10, propuesta.CantidadTotal);
        Assert.Single(propuesta.Lotes);
        Assert.Equal("L-1", propuesta.Lotes[0].NumeroLote);
    }

    [Fact]
    public async Task La_bitacora_arma_los_filtros_con_fechas_iso()
    {
        var manejador = ManejadorFalso.Json(
            HttpStatusCode.OK,
            """{"movimientos":[],"pagina":2,"tamanoPagina":5,"total":0,"totalPaginas":0}""");

        var pagina = await manejador.CrearCliente().Bitacora.ConsultarMovimientosAsync(
            new FiltroBitacora(
                Desde: new DateOnly(2026, 1, 5),
                Hasta: new DateOnly(2026, 2, 1),
                IdMedicamento: 9,
                Tipo: "BAJA",
                Pagina: 2,
                TamanoPagina: 5));

        Assert.Equal(
            "/api/bitacora/movimientos?desde=2026-01-05&hasta=2026-02-01&idMedicamento=9&tipo=BAJA&pagina=2&tamanoPagina=5",
            manejador.UltimaRuta);
        Assert.Equal(2, pagina.Pagina);
    }

    [Fact]
    public async Task Eliminar_usuario_usa_delete_sin_cuerpo()
    {
        var manejador = ManejadorFalso.Json(
            HttpStatusCode.OK,
            """{"idUsuario":4,"nombreUsuario":"ana","nombreCompleto":"Ana Pérez","sesionesCerradas":1}""");

        var eliminado = await manejador.CrearCliente().Usuarios.EliminarAsync(4);

        Assert.Equal(HttpMethod.Delete, manejador.UltimoMetodo);
        Assert.Equal("/api/usuarios/4", manejador.UltimaRuta);
        Assert.Null(manejador.UltimoCuerpo);
        Assert.Equal(1, eliminado.SesionesCerradas);
    }

    [Fact]
    public async Task Cerrar_sesion_acepta_204_sin_contenido()
    {
        var manejador = new ManejadorFalso((_, _) => new HttpResponseMessage(HttpStatusCode.NoContent));

        await manejador.CrearCliente().Sesiones.CerrarSesionAsync();

        Assert.Equal(HttpMethod.Post, manejador.UltimoMetodo);
        Assert.Equal("/api/sesiones/cerrar", manejador.UltimaRuta);
    }

    [Fact]
    public async Task Exportar_lee_el_nombre_y_el_contenido_del_archivo()
    {
        var manejador = new ManejadorFalso((_, _) =>
        {
            var respuesta = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[] { 80, 75, 3, 4 })
            };
            respuesta.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            respuesta.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = "bitacora.xlsx"
            };
            return respuesta;
        });

        var archivo = await manejador.CrearCliente().Bitacora.ExportarMovimientosAsync();

        Assert.Equal("bitacora.xlsx", archivo.NombreArchivo);
        Assert.Equal(new byte[] { 80, 75, 3, 4 }, archivo.Contenido);
        Assert.Equal("/api/bitacora/movimientos/exportacion", manejador.UltimaRuta);
    }

    [Fact]
    public async Task El_error_400_trae_la_lista_de_errores()
    {
        var manejador = ManejadorFalso.Json(
            HttpStatusCode.BadRequest,
            """{"title":"Error de validación","status":400,"detail":"Los datos enviados no son válidos.","errores":["El nombre de usuario es obligatorio.","La contraseña es obligatoria."]}""");

        var error = await Assert.ThrowsAsync<ValidacionApiException>(
            () => manejador.CrearCliente().Sesiones.IniciarSesionAsync("", ""));

        Assert.Equal(HttpStatusCode.BadRequest, error.CodigoEstado);
        Assert.Equal("Los datos enviados no son válidos.", error.Message);
        Assert.Equal(2, error.Errores.Count);
        Assert.Contains("La contraseña es obligatoria.", error.Errores);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, typeof(SesionNoValidaException))]
    [InlineData(HttpStatusCode.Forbidden, typeof(AccesoDenegadoApiException))]
    [InlineData(HttpStatusCode.NotFound, typeof(RecursoNoEncontradoException))]
    [InlineData(HttpStatusCode.UnprocessableEntity, typeof(ReglaDeNegocioException))]
    [InlineData(HttpStatusCode.InternalServerError, typeof(ErrorDelServidorException))]
    public async Task Cada_codigo_HTTP_se_convierte_en_su_excepcion(HttpStatusCode codigo, Type tipoEsperado)
    {
        var manejador = ManejadorFalso.Json(codigo, """{"title":"Titulo","detail":"Detalle del error."}""");

        var error = await Assert.ThrowsAnyAsync<EtbotFarmaException>(
            () => manejador.CrearCliente().Sistema.ObtenerEstadoAsync());

        Assert.IsType(tipoEsperado, error);
        Assert.Equal(codigo, error.CodigoEstado);
        Assert.Equal("Detalle del error.", error.Message);
        Assert.Equal("Titulo", error.Titulo);
    }

    [Fact]
    public async Task Un_error_sin_json_conserva_el_cuerpo_y_usa_un_mensaje_generico()
    {
        var manejador = new ManejadorFalso((_, _) => new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("<html>Bad gateway</html>")
        });

        var error = await Assert.ThrowsAsync<ErrorDelServidorException>(
            () => manejador.CrearCliente().Sistema.ObtenerEstadoAsync());

        Assert.Equal("<html>Bad gateway</html>", error.CuerpoRespuesta);
        Assert.Equal("La API respondió 502.", error.Message);
    }

    [Fact]
    public async Task Un_id_invalido_falla_antes_de_llamar_a_la_API()
    {
        var manejador = ManejadorFalso.Json(HttpStatusCode.OK, "{}");
        var cliente = manejador.CrearCliente();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cliente.Medicamentos.ObtenerParaEditarAsync(0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cliente.Usuarios.EliminarAsync(-1));
        Assert.Null(manejador.UltimaRuta);
    }

    [Fact]
    public async Task Una_solicitud_nula_falla_antes_de_llamar_a_la_API()
    {
        var manejador = ManejadorFalso.Json(HttpStatusCode.OK, "{}");

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => manejador.CrearCliente().Medicamentos.RegistrarAsync(null!));
        Assert.Null(manejador.UltimaRuta);
    }

    [Fact]
    public void El_constructor_con_direccion_acepta_la_url_con_o_sin_barra_final()
    {
        using var sinBarra = new EtbotFarmaCliente("http://localhost:5080");
        using var conBarra = new EtbotFarmaCliente("http://localhost:5080/");

        Assert.NotNull(sinBarra.Sesiones);
        Assert.NotNull(conBarra.Inventario);
    }

    [Fact]
    public void El_constructor_rechaza_direcciones_vacias_y_clientes_sin_direccion_base()
    {
        Assert.Throws<ArgumentException>(() => new EtbotFarmaCliente(" "));
        Assert.Throws<ArgumentException>(() => new EtbotFarmaCliente(new HttpClient()));
        Assert.Throws<ArgumentNullException>(() => new EtbotFarmaCliente((HttpClient)null!));
    }
}
