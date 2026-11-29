using System.Net;
using EtbotFarma.Sdk.Clientes;
using EtbotFarma.Sdk.Internos;

namespace EtbotFarma.Sdk;

public sealed class EtbotFarmaCliente : IDisposable
{
    private readonly HttpClient http;
    private readonly bool esPropietario;
    private bool liberado;

    public SistemaCliente Sistema { get; }

    public SesionesCliente Sesiones { get; }

    public InventarioCliente Inventario { get; }

    public MedicamentosCliente Medicamentos { get; }

    public LotesCliente Lotes { get; }

    public SalidasCliente Salidas { get; }

    public UsuariosCliente Usuarios { get; }

    public BitacoraCliente Bitacora { get; }

    public EtbotFarmaCliente(string direccionBase, TimeSpan? tiempoEspera = null)
        : this(CrearHttp(direccionBase, tiempoEspera), true)
    {
    }

    public EtbotFarmaCliente(HttpClient http)
        : this(http, false)
    {
    }

    private EtbotFarmaCliente(HttpClient http, bool esPropietario)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (http.BaseAddress is null)
        {
            throw new ArgumentException("El HttpClient debe tener BaseAddress.", nameof(http));
        }

        this.http = http;
        this.esPropietario = esPropietario;

        var transporte = new TransporteHttp(http);
        Sistema = new SistemaCliente(transporte);
        Sesiones = new SesionesCliente(transporte);
        Inventario = new InventarioCliente(transporte);
        Medicamentos = new MedicamentosCliente(transporte);
        Lotes = new LotesCliente(transporte);
        Salidas = new SalidasCliente(transporte);
        Usuarios = new UsuariosCliente(transporte);
        Bitacora = new BitacoraCliente(transporte);
    }

    public void Dispose()
    {
        if (liberado)
        {
            return;
        }

        if (esPropietario)
        {
            http.Dispose();
        }

        liberado = true;
    }

    private static HttpClient CrearHttp(string direccionBase, TimeSpan? tiempoEspera)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(direccionBase);
        var direccion = direccionBase.EndsWith('/') ? direccionBase : direccionBase + "/";
        var espera = tiempoEspera ?? TimeSpan.FromSeconds(30);
        if (espera <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(tiempoEspera), "El tiempo de espera debe ser mayor que cero.");
        }

        var manejador = new HttpClientHandler
        {
            UseCookies = true,
            CookieContainer = new CookieContainer()
        };

        return new HttpClient(manejador, true)
        {
            BaseAddress = new Uri(direccion, UriKind.Absolute),
            Timeout = espera
        };
    }
}
