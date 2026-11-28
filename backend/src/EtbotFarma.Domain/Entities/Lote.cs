using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using EtbotFarma.Domain.Common;
using EtbotFarma.Domain.Enums;

namespace EtbotFarma.Domain.Entities;

/// <summary>
/// Lote específico de un medicamento con su fecha de caducidad y existencias. Tabla: lote.
/// </summary>
public class Lote : Entity<int>
{
    private static readonly Regex PatronNumeroLote = new("^[a-zA-Z0-9-]+$", RegexOptions.Compiled);

    public int IdMedicamento { get; private set; }
    public string NumeroLote { get; private set; } = string.Empty;
    public DateOnly FechaCaducidad { get; private set; }
    public int Stock { get; private set; }
    public bool Activo { get; private set; } = true;
    public DateOnly FechaEntrada { get; private set; }

    private Lote() { }

    /// <summary>
    /// Crea el lote inicial de un medicamento nuevo.
    /// HU-06 escenarios 2, 3, 10, 11, 12 y 13.
    /// </summary>
    public static Lote Crear(
        int idMedicamento,
        string numeroLote,
        DateOnly fechaCaducidad,
        int cantidadInicial,
        DateOnly fechaHoy)
    {
        var loteNormalizado = numeroLote?.Trim() ?? string.Empty;

        // HU-06 escenario 13: solo letras, números y guiones, máximo 50 caracteres
        if (string.IsNullOrWhiteSpace(loteNormalizado)
            || loteNormalizado.Length > 50
            || !PatronNumeroLote.IsMatch(loteNormalizado))
        {
            throw new DomainException("El número de lote solo puede tener letras, números y guiones.");
        }

        // HU-06 escenario 12: la cantidad debe ser 0 o mayor
        if (cantidadInicial < 0)
        {
            throw new DomainException("La cantidad debe ser un número entero de 0 o más.");
        }

        // HU-06 escenario 10: no se permite registrar un lote caducado (hoy o anterior)
        if (fechaCaducidad <= fechaHoy)
        {
            throw new DomainException("No se puede registrar un lote caducado.");
        }

        return new Lote
        {
            IdMedicamento = idMedicamento,
            NumeroLote = loteNormalizado,
            FechaCaducidad = fechaCaducidad,
            Stock = cantidadInicial,
            FechaEntrada = fechaHoy
        };
    }

    /// <summary>
    /// Crea un nuevo lote para reabastecer un medicamento existente (HU-07 escenarios 3, 4 y 5).
    /// A diferencia del alta inicial, la cantidad debe ser estrictamente mayor a 0.
    /// </summary>
    public static Lote CrearEntrada(
        int idMedicamento,
        string numeroLote,
        DateOnly fechaCaducidad,
        int cantidad,
        DateOnly fechaHoy)
    {
        if (idMedicamento <= 0)
            throw new DomainException("Debe seleccionar un medicamento válido.");

        if (cantidad <= 0)
            throw new DomainException("La cantidad de entrada debe ser un número entero mayor que cero.");

        return Crear(idMedicamento, numeroLote, fechaCaducidad, cantidad, fechaHoy);
    }

    public void AsignarId(int id) => Id = id;

    /// <summary>
    /// Calcula el color del semáforo de caducidad en meses calendario (HU-06 escenarios 11 y 20).
    /// Rojo: <= 3 meses · Amarillo: > 3 y <= 12 meses · Verde: > 12 meses.
    /// </summary>
    public SemaforoCaducidad ObtenerSemaforo(DateOnly fechaHoy)
    {
        if (FechaCaducidad <= fechaHoy.AddMonths(3))
            return SemaforoCaducidad.Rojo;

        if (FechaCaducidad <= fechaHoy.AddMonths(12))
            return SemaforoCaducidad.Amarillo;

        return SemaforoCaducidad.Verde;
    }

    /// <summary>
    /// Indica si el lote ya venció: su fecha de caducidad es igual o anterior a hoy.
    /// Un lote caducado siempre se clasifica en Rojo (ObtenerSemaforo), pero además lleva esta
    /// marca para que la capa de presentación muestre la etiqueta de alerta "CADUCADO" (HU-10 escenario 5)
    /// y para que las existencias "vigentes" lo excluyan aunque todavía tenga unidades (HU-11).
    /// </summary>
    public bool EstaCaducado(DateOnly fechaHoy) => FechaCaducidad <= fechaHoy;

    public bool PuedeDarseDeBaja(DateOnly fechaHoy) =>
        Stock > 0 && ObtenerSemaforo(fechaHoy) == SemaforoCaducidad.Rojo;

    public int DarDeBaja(DateOnly fechaHoy, int cantidadConsultada)
    {
        if (!PuedeDarseDeBaja(fechaHoy) || Stock != cantidadConsultada)
            throw new DomainException(MensajeNoElegible);

        var cantidadRetirada = Stock;
        Stock = 0;
        return cantidadRetirada;
    }

    public int Eliminar()
    {
        if (!Activo)
        {
            throw new DomainException("El lote ya está eliminado.");
        }

        var unidades = Stock;
        Stock = 0;
        Activo = false;
        return unidades;
    }

    public string DatosParaAuditoria(int unidades) => JsonSerializer.Serialize(new
    {
        numeroLote = NumeroLote,
        fechaCaducidad = FechaCaducidad.ToString("yyyy-MM-dd"),
        unidades,
        activo = Activo
    }, OpcionesJson);

    private static readonly JsonSerializerOptions OpcionesJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public const string MensajeNoElegible = "El lote ya no es elegible.";

    public static Lote Reconstruir(
        int id,
        int idMedicamento,
        string numeroLote,
        DateOnly fechaCaducidad,
        int stock,
        DateOnly fechaEntrada,
        bool activo = true)
    {
        return new Lote
        {
            Activo = activo,
            Id = id,
            IdMedicamento = idMedicamento,
            NumeroLote = numeroLote,
            FechaCaducidad = fechaCaducidad,
            Stock = stock,
            FechaEntrada = fechaEntrada
        };
    }
}