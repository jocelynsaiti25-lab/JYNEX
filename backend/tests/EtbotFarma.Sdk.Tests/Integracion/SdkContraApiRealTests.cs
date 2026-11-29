using EtbotFarma.Sdk.Excepciones;
using EtbotFarma.Sdk.Modelos;

namespace EtbotFarma.Sdk.Tests.Integracion;

[Trait("Category", "Integracion")]
public class SdkContraApiRealTests(ApiParaSdk api) : IClassFixture<ApiParaSdk>
{
    private static readonly string ContraseniaAdmin =
        Environment.GetEnvironmentVariable("AdministradorInicial__Contrasenia") ?? "Prueba123!";

    private static string Unico() => Guid.NewGuid().ToString("N")[..8];

    private static string Fecha(int meses) =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(meses).ToString("yyyy-MM-dd");

    private async Task<EtbotFarmaCliente> ComoAdministradorAsync()
    {
        var cliente = api.CrearCliente();
        await cliente.Sesiones.IniciarSesionAsync("admin", ContraseniaAdmin);
        return cliente;
    }

    private static async Task<MedicamentoRegistrado> RegistrarMedicamentoAsync(EtbotFarmaCliente cliente, string cantidad = "100") =>
        await cliente.Medicamentos.RegistrarAsync(new RegistrarMedicamentoRequest(
            $"SDK Paracetamol {Unico()}",
            "Paracetamol",
            "Tabletas",
            "500 mg",
            false,
            "L-001",
            Fecha(24),
            cantidad));

    [Fact]
    public async Task El_estado_del_sistema_responde_sin_iniciar_sesion()
    {
        var estado = await api.CrearCliente().Sistema.ObtenerEstadoAsync();

        Assert.False(string.IsNullOrWhiteSpace(estado.Aplicacion));
        Assert.False(string.IsNullOrWhiteSpace(estado.Version));
    }

    [Fact]
    public async Task Inicia_la_sesion_la_conserva_y_la_cierra()
    {
        var cliente = api.CrearCliente();

        var sesion = await cliente.Sesiones.IniciarSesionAsync("admin", ContraseniaAdmin);
        var actual = await cliente.Sesiones.ObtenerActualAsync();

        Assert.Equal("Administrador", sesion.Rol);
        Assert.Equal(sesion.IdUsuario, actual.IdUsuario);

        await cliente.Sesiones.CerrarSesionAsync();

        await Assert.ThrowsAsync<SesionNoValidaException>(() => cliente.Sesiones.ObtenerActualAsync());
    }

    [Fact]
    public async Task Una_contrasenia_incorrecta_lanza_SesionNoValida()
    {
        var error = await Assert.ThrowsAsync<SesionNoValidaException>(
            () => api.CrearCliente().Sesiones.IniciarSesionAsync("admin", "Equivocada1"));

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, error.CodigoEstado);
        Assert.Contains("Usuario o contraseña incorrectos.", error.Message);
    }

    [Fact]
    public async Task Datos_vacios_lanzan_Validacion_con_los_errores_del_servidor()
    {
        var error = await Assert.ThrowsAsync<ValidacionApiException>(
            () => api.CrearCliente().Sesiones.IniciarSesionAsync("", ""));

        Assert.Contains("El nombre de usuario es obligatorio.", error.Errores);
        Assert.Contains("La contraseña es obligatoria.", error.Errores);
    }

    [Fact]
    public async Task Sin_sesion_el_inventario_lanza_SesionNoValida()
    {
        await Assert.ThrowsAsync<SesionNoValidaException>(() => api.CrearCliente().Inventario.ConsultarAsync());
    }

    [Fact]
    public async Task Un_medicamento_que_no_existe_lanza_RecursoNoEncontrado()
    {
        var cliente = await ComoAdministradorAsync();

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(
            () => cliente.Medicamentos.ObtenerParaEditarAsync(999999));
    }

    [Fact]
    public async Task Flujo_completo_de_inventario_registro_entrada_salida_bitacora_y_eliminacion()
    {
        var cliente = await ComoAdministradorAsync();

        var medicamento = await RegistrarMedicamentoAsync(cliente);
        Assert.Equal(100, medicamento.Stock);

        var inventario = await cliente.Inventario.ConsultarAsync(termino: medicamento.NombreComercial);
        Assert.Contains(inventario, i => i.IdMedicamento == medicamento.IdMedicamento && i.Existencias == 100);

        var entrada = await cliente.Lotes.RegistrarEntradaAsync(
            new RegistrarEntradaLoteRequest(medicamento.IdMedicamento, "L-002", Fecha(24), "50"));
        Assert.Equal(150, entrada.ExistenciasTotalesActualizadas);

        var activos = await cliente.Lotes.BuscarMedicamentosActivosAsync(medicamento.NombreComercial);
        Assert.Contains(activos, a => a.IdMedicamento == medicamento.IdMedicamento);

        var actualizado = await cliente.Medicamentos.ActualizarStockMinimoAsync(medicamento.IdMedicamento, 5);
        Assert.Equal(5, actualizado.StockMinimo);
        var stock = await cliente.Medicamentos.ConsultarStockMinimoAsync();
        Assert.Contains(stock, s => s.IdMedicamento == medicamento.IdMedicamento && s.StockMinimo == 5);

        var disponibles = await cliente.Salidas.BuscarMedicamentosAsync(medicamento.NombreComercial);
        Assert.Contains(disponibles, d => d.IdMedicamento == medicamento.IdMedicamento);

        var propuesta = await cliente.Salidas.ProponerAsync(medicamento.IdMedicamento, "10");
        Assert.Equal(10, propuesta.CantidadTotal);
        Assert.NotEmpty(propuesta.Lotes);

        var salida = await cliente.Salidas.RegistrarAsync(new RegistrarSalidaRequest(medicamento.IdMedicamento, "10"));
        Assert.Equal(10, salida.CantidadTotal);
        Assert.True(salida.IdMovimiento > 0);

        var pagina = await cliente.Bitacora.ConsultarMovimientosAsync(
            new FiltroBitacora(IdMedicamento: medicamento.IdMedicamento));
        Assert.True(pagina.Total >= 3);
        Assert.Contains(pagina.Movimientos, m => m.Tipo.Equals("SALIDA", StringComparison.OrdinalIgnoreCase));

        var medicamentosBitacora = await cliente.Bitacora.ListarMedicamentosAsync();
        Assert.Contains(medicamentosBitacora, m => m.IdMedicamento == medicamento.IdMedicamento);

        var archivo = await cliente.Bitacora.ExportarMovimientosAsync(
            new FiltroBitacora(IdMedicamento: medicamento.IdMedicamento));
        Assert.True(archivo.Contenido.Length > 4);
        Assert.Equal((byte)'P', archivo.Contenido[0]);
        Assert.Equal((byte)'K', archivo.Contenido[1]);

        var resumen = await cliente.Inventario.ObtenerResumenEliminacionAsync(medicamento.IdMedicamento);
        Assert.Equal(2, resumen.LotesActivos);
        Assert.Equal(140, resumen.UnidadesTotales);

        var eliminacion = await cliente.Inventario.EliminarMedicamentoAsync(
            medicamento.IdMedicamento, "Prueba automática del SDK");
        Assert.Equal(2, eliminacion.LotesEliminados);
        Assert.Equal(140, eliminacion.UnidadesDadasDeBaja);

        var despues = await cliente.Inventario.ConsultarAsync(termino: medicamento.NombreComercial);
        Assert.DoesNotContain(despues, i => i.IdMedicamento == medicamento.IdMedicamento);
    }

    [Fact]
    public async Task Edita_un_medicamento_y_lo_ve_con_los_cambios()
    {
        var cliente = await ComoAdministradorAsync();
        var medicamento = await RegistrarMedicamentoAsync(cliente, "0");

        var original = await cliente.Medicamentos.ObtenerParaEditarAsync(medicamento.IdMedicamento);
        var resultado = await cliente.Medicamentos.EditarAsync(
            medicamento.IdMedicamento,
            new EditarMedicamentoRequest(
                original.NombreComercial,
                original.NombreSustancia,
                "Jarabe",
                original.Concentracion,
                original.EsControlado));
        var editado = await cliente.Medicamentos.ObtenerParaEditarAsync(medicamento.IdMedicamento);

        Assert.True(resultado.SeGuardaronCambios);
        Assert.Equal("Jarabe", editado.Presentacion);
    }

    [Fact]
    public async Task Gestion_de_usuarios_y_permisos_del_Empleado()
    {
        var admin = await ComoAdministradorAsync();
        var sufijo = Unico();
        var nombreUsuario = $"sdk.{sufijo}";

        var creado = await admin.Usuarios.CrearAsync(new CrearUsuarioRequest(
            "Maria",
            "Prueba Sdk",
            nombreUsuario,
            $"sdk.{sufijo}@etbotfarma.com",
            "5512345678",
            "Farmacia#2026",
            2));
        Assert.Equal(nombreUsuario, creado.NombreUsuario);

        var lista = await admin.Usuarios.ListarAsync(sufijo);
        Assert.Contains(lista, u => u.IdUsuario == creado.IdUsuario);

        var cuenta = await admin.Usuarios.ObtenerAsync(creado.IdUsuario);
        Assert.Equal(nombreUsuario, cuenta.NombreUsuario);
        Assert.True(cuenta.Activo);

        var reasignada = await admin.Usuarios.ReasignarContraseniaAsync(
            creado.IdUsuario, "Farmacia#2027", "Farmacia#2027");
        Assert.False(reasignada.EraSuPropiaCuenta);

        var empleado = api.CrearCliente();
        var sesionEmpleado = await empleado.Sesiones.IniciarSesionAsync(nombreUsuario, "Farmacia#2027");
        Assert.Equal("Empleado", sesionEmpleado.Rol);
        await Assert.ThrowsAsync<AccesoDenegadoApiException>(() => empleado.Usuarios.ListarAsync());
        await Assert.ThrowsAsync<AccesoDenegadoApiException>(() => empleado.Bitacora.ListarMedicamentosAsync());

        var eliminado = await admin.Usuarios.EliminarAsync(creado.IdUsuario);
        Assert.Equal(creado.IdUsuario, eliminado.IdUsuario);

        await Assert.ThrowsAsync<SesionNoValidaException>(
            () => api.CrearCliente().Sesiones.IniciarSesionAsync(nombreUsuario, "Farmacia#2027"));
    }
}
