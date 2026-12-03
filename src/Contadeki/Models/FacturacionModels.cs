namespace Contadeki.Models;

/// <summary>Representa a un cliente de un entorno de trabajo.</summary>
public sealed class Cliente
{
    /// <summary>Obtiene o establece el identificador del cliente en su entorno.</summary>
    public int Id
    {
        get;
        set;
    }

    /// <summary>Obtiene el nombre del cliente.</summary>
    public required string Nombre
    {
        get;
        init;
    }

    /// <summary>Obtiene el teléfono principal del cliente.</summary>
    public required string Telefono1
    {
        get;
        init;
    }

    /// <summary>Obtiene el teléfono alternativo del cliente.</summary>
    public string? Telefono2
    {
        get;
        init;
    }

    /// <summary>Obtiene el correo electrónico del cliente.</summary>
    public string? Email
    {
        get;
        init;
    }

    /// <summary>Obtiene la dirección del cliente.</summary>
    public required string Direccion
    {
        get;
        init;
    }

    /// <summary>Obtiene el identificador fiscal del cliente.</summary>
    public required string Nif
    {
        get;
        init;
    }
}

/// <summary>Representa una factura con los datos de facturación recogidos al darla de alta.</summary>
public sealed class Factura
{
    public bool? Pagada
    {
        get;
        set;
    }
    public DateTime? Vencimiento
    {
        get;
        set;
    }
    public string? Emisor
    {
        get;
        init;
    }
    public string? NifEmisor
    {
        get;
        init;
    }
    public string? DireccionEmisor
    {
        get;
        init;
    }
    public string? FormaPago
    {
        get;
        init;
    }
    public string? Iban
    {
        get;
        init;
    }
    public string EstadoCobro => Pagada switch
    {
        true => "Pagada",
        false when Vencimiento?.Date < DateTime.Today => "Vencida",
        false => "Pendiente",
        null => "Sin registrar"
    };

    /// <summary>Indica el tipo de IVA aplicado a la base imponible.</summary>
    public const decimal TasaIva = 0.21m;

    /// <summary>Obtiene o establece el identificador de la factura en su entorno.</summary>
    public int Id
    {
        get;
        set;
    }

    /// <summary>Obtiene el identificador del cliente asociado a la factura.</summary>
    public int ClienteId
    {
        get;
        init;
    }

    /// <summary>Obtiene la fecha de recepción del equipo.</summary>
    public DateTime FechaEntrada
    {
        get;
        init;
    }

    /// <summary>Obtiene la fecha de salida del equipo.</summary>
    public DateTime FechaSalida
    {
        get;
        init;
    }

    /// <summary>Obtiene el número del albarán asociado.</summary>
    public required string NumeroAlbaran
    {
        get;
        init;
    }

    /// <summary>Obtiene el nombre que figura en la factura.</summary>
    public required string Nombre
    {
        get;
        init;
    }

    /// <summary>Obtiene la dirección que figura en la factura.</summary>
    public required string Direccion
    {
        get;
        init;
    }

    /// <summary>Obtiene el teléfono principal que figura en la factura.</summary>
    public required string Telefono1
    {
        get;
        init;
    }

    /// <summary>Obtiene el teléfono alternativo que figura en la factura.</summary>
    public string? Telefono2
    {
        get;
        init;
    }

    /// <summary>Obtiene el identificador fiscal que figura en la factura.</summary>
    public required string Nif
    {
        get;
        init;
    }

    /// <summary>Obtiene la marca del equipo.</summary>
    public string? Marca
    {
        get;
        init;
    }

    /// <summary>Obtiene el modelo del equipo.</summary>
    public required string Modelo
    {
        get;
        init;
    }

    /// <summary>Obtiene los síntomas observados en el equipo.</summary>
    public required string SintomasObservados
    {
        get;
        init;
    }

    /// <summary>Obtiene el importe de la mano de obra.</summary>
    public decimal ManoObra
    {
        get;
        init;
    }

    /// <summary>Obtiene el importe de material independiente de las líneas.</summary>
    public decimal Material
    {
        get;
        init;
    }

    /// <summary>Obtiene las líneas con sus cantidades y precios unitarios.</summary>
    public IReadOnlyList<LineaFactura> Lineas
    {
        get;
        init;
    } = [];

    /// <summary>Obtiene la base imponible antes de aplicar el IVA.</summary>
    public decimal Subtotal => ManoObra + Material + Lineas.Sum(static linea => linea.Importe);

    /// <summary>Obtiene el importe del IVA.</summary>
    public decimal Iva => Subtotal * TasaIva;

    /// <summary>Obtiene el importe total de la factura con IVA.</summary>
    public decimal Total => CalcularImportes().Total;

    /// <summary>Obtiene las notas de la factura.</summary>
    public string? Notas
    {
        get;
        init;
    }

    /// <summary>Calcula la base imponible, el IVA y el total en una sola pasada por las líneas.</summary>
    /// <returns>Los tres importes decimales antes de aplicar el formato de presentación.</returns>
    public (decimal Subtotal, decimal Iva, decimal Total) CalcularImportes()
    {
        var subtotal = Subtotal;
        var iva = subtotal * TasaIva;
        return (subtotal, iva, subtotal + iva);
    }
}

/// <summary>Representa un concepto facturado con una cantidad y un precio unitario.</summary>
public sealed record LineaFactura
{
    /// <summary>Obtiene la descripción del concepto.</summary>
    public string? Descripcion
    {
        get;
        init;
    }

    /// <summary>Obtiene el número de unidades facturadas.</summary>
    public int Cantidad
    {
        get;
        init;
    }

    /// <summary>Obtiene el precio de cada unidad.</summary>
    public decimal Precio
    {
        get;
        init;
    }

    /// <summary>Obtiene el importe de todas las unidades antes de aplicar el IVA.</summary>
    public decimal Importe => Precio * Cantidad;
}

/// <summary>Agrupa los clientes y las facturas de un entorno de trabajo.</summary>
public sealed class Entorno
{
    /// <summary>Obtiene el identificador del entorno.</summary>
    public int Id
    {
        get;
        init;
    }

    /// <summary>Obtiene o establece el nombre del entorno.</summary>
    public required string Nombre
    {
        get;
        set;
    }

    internal byte[]? Logo
    {
        get;
        set;
    }

    /// <summary>Obtiene la colección de clientes del entorno.</summary>
    public List<Cliente> Clientes
    {
        get;
    } = [];

    /// <summary>Obtiene la colección de facturas del entorno.</summary>
    public List<Factura> Facturas
    {
        get;
    } = [];
}
