using Microsoft.Data.Sqlite;
using Contadeki.Models;

namespace Contadeki.Data;

internal sealed class BaseDatos(string ruta)
{
    internal static string RutaPredeterminada =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Contadeki", "contadeki.db");

    private readonly string _conexion = new SqliteConnectionStringBuilder
    {
        DataSource = ruta,
        ForeignKeys = true,
        Pooling = false,
        DefaultTimeout = 5
    }.ToString();

    internal void Inicializar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
        EjecutarEnTransaccion(transaccion =>
        {
            using var version = CrearComando(transaccion, "PRAGMA user_version");
            switch ((long)version.ExecuteScalar()!)
            {
                case 3:
                    return 0;
                case 2:
                    AgregarConfiguracion(transaccion);
                    return 0;
                case 1:
                    AgregarDatosFacturacion(transaccion);
                    AgregarConfiguracion(transaccion);
                    return 0;
                case 0:
                    break;
                default:
                    throw new InvalidDataException("Versión de la base de datos incompatible.");
            }

            using var esquema = CrearComando(transaccion, """
                CREATE TABLE Entornos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT, Nombre TEXT NOT NULL,
                    UltimoCliente INTEGER NOT NULL DEFAULT 0, UltimaFactura INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE Clientes (
                    EntornoId INTEGER NOT NULL REFERENCES Entornos ON DELETE CASCADE, Id INTEGER NOT NULL,
                    Nombre TEXT NOT NULL, Telefono1 TEXT NOT NULL, Telefono2 TEXT, Email TEXT,
                    Direccion TEXT NOT NULL, NIF TEXT NOT NULL, PRIMARY KEY (EntornoId, Id));
                CREATE TABLE Facturas (
                    EntornoId INTEGER NOT NULL REFERENCES Entornos ON DELETE CASCADE, Id INTEGER NOT NULL,
                    ClienteId INTEGER NOT NULL, FechaEntrada INTEGER NOT NULL, FechaSalida INTEGER NOT NULL,
                    NumeroAlbaran TEXT NOT NULL, Nombre TEXT NOT NULL, Direccion TEXT NOT NULL,
                    Telefono1 TEXT NOT NULL, Telefono2 TEXT, NIF TEXT NOT NULL, Marca TEXT, Modelo TEXT NOT NULL,
                    SintomasObservados TEXT NOT NULL, ManoObra TEXT NOT NULL, Material TEXT NOT NULL, Notas TEXT,
                    PRIMARY KEY (EntornoId, Id), FOREIGN KEY (EntornoId, ClienteId) REFERENCES Clientes);
                CREATE INDEX FacturasPorCliente ON Facturas (EntornoId, ClienteId);
                CREATE TABLE LineasFactura (
                    EntornoId INTEGER NOT NULL, FacturaId INTEGER NOT NULL, Posicion INTEGER NOT NULL,
                    Descripcion TEXT, Cantidad INTEGER NOT NULL, Precio TEXT NOT NULL,
                    PRIMARY KEY (EntornoId, FacturaId, Posicion),
                    FOREIGN KEY (EntornoId, FacturaId) REFERENCES Facturas ON DELETE CASCADE);
                """);
            esquema.ExecuteNonQuery();
            AgregarDatosFacturacion(transaccion);
            AgregarConfiguracion(transaccion);
            return 0;
        });
    }

    private static void AgregarDatosFacturacion(SqliteTransaction transaccion)
    {
        using var comando = CrearComando(transaccion, """
            ALTER TABLE Facturas ADD COLUMN Emisor TEXT;
            ALTER TABLE Facturas ADD COLUMN NifEmisor TEXT;
            ALTER TABLE Facturas ADD COLUMN DireccionEmisor TEXT;
            ALTER TABLE Facturas ADD COLUMN FormaPago TEXT;
            ALTER TABLE Facturas ADD COLUMN Iban TEXT;
            CREATE TABLE Cobros (EntornoId INTEGER NOT NULL, FacturaId INTEGER NOT NULL,
                Pagada INTEGER NOT NULL, Vencimiento INTEGER, PRIMARY KEY (EntornoId, FacturaId),
                FOREIGN KEY (EntornoId, FacturaId) REFERENCES Facturas ON DELETE CASCADE);
            PRAGMA user_version = 2;
            """);
        comando.ExecuteNonQuery();
    }

    private static void AgregarConfiguracion(SqliteTransaction transaccion)
    {
        using var comando = CrearComando(transaccion, """
            ALTER TABLE Entornos ADD COLUMN Logo BLOB;
            CREATE TABLE Configuracion (Id INTEGER PRIMARY KEY CHECK(Id=1), Tema INTEGER NOT NULL);
            INSERT INTO Configuracion VALUES (1, $sistema);
            PRAGMA user_version=3;
            """, ("sistema", (int)SystemColorMode.System));
        comando.ExecuteNonQuery();
    }

    internal SystemColorMode LeerTema() => EjecutarEnTransaccion(transaccion =>
    {
        using var comando = CrearComando(transaccion, "SELECT Tema FROM Configuracion WHERE Id=1");
        return (SystemColorMode)Convert.ToInt32(comando.ExecuteScalar());
    }, lectura: true);

    internal void GuardarConfiguracion(SystemColorMode tema, int? entornoModificado, byte[]? logo) =>
        EjecutarEnTransaccion(transaccion =>
        {
            if (entornoModificado is int id)
            {
                using var cambio = CrearComando(transaccion, "UPDATE Entornos SET Logo=$logo WHERE Id=$id", ("id", id), ("logo", logo));
                if (cambio.ExecuteNonQuery() != 1)
                {
                    throw new InvalidOperationException("El entorno ya no existe.");
                }
            }
            using var comando = CrearComando(transaccion, "UPDATE Configuracion SET Tema=$tema WHERE Id=1", ("tema", (int)tema));
            return comando.ExecuteNonQuery();
        });

    internal Entorno[] CargarEntornos() => EjecutarEnTransaccion(transaccion =>
    {
        var entornos = new Dictionary<int, Entorno>();
        Leer(transaccion, "SELECT Id, Nombre, Logo FROM Entornos ORDER BY Id", lector =>
        {
            var entorno = new Entorno
            {
                Id = lector.GetInt32(0),
                Nombre = lector.GetString(1),
                Logo = lector.IsDBNull(2) ? null : (byte[])lector[2]
            };
            entornos.Add(entorno.Id, entorno);
        });
        Leer(transaccion, """
            SELECT EntornoId, Id, Nombre, Telefono1, Telefono2, Email, Direccion, NIF
            FROM Clientes ORDER BY EntornoId, Id
            """, lector => entornos[lector.GetInt32(0)].Clientes.Add(new Cliente
        {
            Id = lector.GetInt32(1),
            Nombre = lector.GetString(2),
            Telefono1 = lector.GetString(3),
            Telefono2 = LeerTextoOpcional(lector, 4),
            Email = LeerTextoOpcional(lector, 5),
            Direccion = lector.GetString(6),
            Nif = lector.GetString(7)
        }));
        var lineas = new Dictionary<(int Entorno, int Factura), List<LineaFactura>>();
        Leer(transaccion, """
            SELECT f.EntornoId, Id, ClienteId, FechaEntrada, FechaSalida, NumeroAlbaran, Nombre, Direccion,
                   Telefono1, Telefono2, NIF, Marca, Modelo, SintomasObservados, ManoObra, Material, Notas,
                   c.Pagada, c.Vencimiento, Emisor, NifEmisor, DireccionEmisor, FormaPago, Iban
            FROM Facturas f LEFT JOIN Cobros c ON c.EntornoId=f.EntornoId AND c.FacturaId=f.Id
            ORDER BY f.EntornoId, Id
            """, lector =>
        {
            var conceptos = new List<LineaFactura>();
            lineas.Add((lector.GetInt32(0), lector.GetInt32(1)), conceptos);
            entornos[lector.GetInt32(0)].Facturas.Add(new Factura
            {
                Id = lector.GetInt32(1),
                ClienteId = lector.GetInt32(2),
                FechaEntrada = DateTime.FromBinary(lector.GetInt64(3)),
                FechaSalida = DateTime.FromBinary(lector.GetInt64(4)),
                NumeroAlbaran = lector.GetString(5),
                Nombre = lector.GetString(6),
                Direccion = lector.GetString(7),
                Telefono1 = lector.GetString(8),
                Telefono2 = LeerTextoOpcional(lector, 9),
                Nif = lector.GetString(10),
                Marca = LeerTextoOpcional(lector, 11),
                Modelo = lector.GetString(12),
                SintomasObservados = lector.GetString(13),
                ManoObra = lector.GetDecimal(14),
                Material = lector.GetDecimal(15),
                Notas = LeerTextoOpcional(lector, 16),
                Lineas = conceptos,
                Pagada = lector.IsDBNull(17) ? null : lector.GetBoolean(17),
                Vencimiento = lector.IsDBNull(18) ? null : DateTime.FromBinary(lector.GetInt64(18)),
                Emisor = LeerTextoOpcional(lector, 19),
                NifEmisor = LeerTextoOpcional(lector, 20),
                DireccionEmisor = LeerTextoOpcional(lector, 21),
                FormaPago = LeerTextoOpcional(lector, 22),
                Iban = LeerTextoOpcional(lector, 23)
            });
        });
        Leer(transaccion, """
            SELECT EntornoId, FacturaId, Descripcion, Cantidad, Precio FROM LineasFactura
            ORDER BY EntornoId, FacturaId, Posicion
            """, lector => lineas[(lector.GetInt32(0), lector.GetInt32(1))].Add(new LineaFactura
        {
            Descripcion = LeerTextoOpcional(lector, 2),
            Cantidad = lector.GetInt32(3),
            Precio = lector.GetDecimal(4)
        }));
        return entornos.Values.ToArray();
    }, lectura: true);

    internal int CrearEntorno(string nombre) => EjecutarEnTransaccion(transaccion =>
    {
        using var comando = CrearComando(transaccion, "INSERT INTO Entornos (Nombre) VALUES ($nombre) RETURNING Id", ("nombre", nombre));
        return checked((int)(long)comando.ExecuteScalar()!);
    });

    internal void RenombrarEntorno(int id, string nombre) =>
        CambiarFila("UPDATE Entornos SET Nombre=$nombre WHERE Id=$id", ("id", id), ("nombre", nombre));

    internal void EliminarEntorno(int id) => CambiarFila("DELETE FROM Entornos WHERE Id=$id", ("id", id));

    internal void EliminarCliente(int entorno, int id) =>
        CambiarFila("DELETE FROM Clientes WHERE EntornoId=$entorno AND Id=$id", ("entorno", entorno), ("id", id));

    internal void EliminarFactura(int entorno, int id) =>
        CambiarFila("DELETE FROM Facturas WHERE EntornoId=$entorno AND Id=$id", ("entorno", entorno), ("id", id));

    internal int CrearCliente(int entorno, Cliente cliente) => EjecutarEnTransaccion(transaccion =>
    {
        using var numero = CrearComando(transaccion, """
            UPDATE Entornos SET UltimoCliente=UltimoCliente+1 WHERE Id=$entorno RETURNING UltimoCliente
            """, ("entorno", entorno));
        var id = LeerNumero(numero);
        InsertarCliente(transaccion, entorno, id, cliente);
        return id;
    });

    private static void InsertarCliente(SqliteTransaction transaccion, int entorno, int id, Cliente cliente)
    {
        using var comando = CrearComando(transaccion, """
            INSERT INTO Clientes (EntornoId, Id, Nombre, Telefono1, Telefono2, Email, Direccion, NIF)
            VALUES ($entorno, $id, $nombre, $tel1, $tel2, $email, $direccion, $nif)
            """, ("entorno", entorno), ("id", id), ("nombre", cliente.Nombre), ("tel1", cliente.Telefono1),
            ("tel2", cliente.Telefono2), ("email", cliente.Email), ("direccion", cliente.Direccion), ("nif", cliente.Nif));
        comando.ExecuteNonQuery();
    }

    internal int CrearFactura(int entorno, Factura factura) => EjecutarEnTransaccion(transaccion =>
    {
        using var numero = CrearComando(transaccion, """
            UPDATE Entornos SET UltimaFactura=UltimaFactura+1 WHERE Id=$entorno RETURNING UltimaFactura
            """, ("entorno", entorno));
        var id = LeerNumero(numero);
        InsertarFactura(transaccion, entorno, id, factura);
        return id;
    });

    private static void InsertarFactura(SqliteTransaction transaccion, int entorno, int id, Factura factura)
    {
        using var comando = CrearComando(transaccion, """
            INSERT INTO Facturas (EntornoId, Id, ClienteId, FechaEntrada, FechaSalida, NumeroAlbaran, Nombre,
                Direccion, Telefono1, Telefono2, NIF, Marca, Modelo, SintomasObservados, ManoObra, Material, Notas,
                Emisor, NifEmisor, DireccionEmisor, FormaPago, Iban)
            VALUES ($entorno, $id, $cliente, $entrada, $salida, $albaran, $nombre, $direccion, $tel1, $tel2,
                $nif, $marca, $modelo, $sintomas, $manoObra, $material, $notas, $emisor, $nifEmisor, $direccionEmisor, $formaPago, $iban)
            """, ("entorno", entorno), ("id", id), ("cliente", factura.ClienteId), ("entrada", factura.FechaEntrada.ToBinary()),
            ("salida", factura.FechaSalida.ToBinary()), ("albaran", factura.NumeroAlbaran), ("nombre", factura.Nombre),
            ("direccion", factura.Direccion), ("tel1", factura.Telefono1), ("tel2", factura.Telefono2), ("nif", factura.Nif),
            ("marca", factura.Marca), ("modelo", factura.Modelo), ("sintomas", factura.SintomasObservados),
            ("manoObra", factura.ManoObra), ("material", factura.Material), ("notas", factura.Notas),
            ("emisor", factura.Emisor), ("nifEmisor", factura.NifEmisor), ("direccionEmisor", factura.DireccionEmisor),
            ("formaPago", factura.FormaPago), ("iban", factura.Iban));
        comando.ExecuteNonQuery();
        for (var i = 0; i < factura.Lineas.Count; i++)
        {
            var linea = factura.Lineas[i];
            using var concepto = CrearComando(transaccion, """
                INSERT INTO LineasFactura (EntornoId, FacturaId, Posicion, Descripcion, Cantidad, Precio)
                VALUES ($entorno, $id, $posicion, $descripcion, $cantidad, $precio)
                """, ("entorno", entorno), ("id", id), ("posicion", i), ("descripcion", linea.Descripcion),
                ("cantidad", linea.Cantidad), ("precio", linea.Precio));
            concepto.ExecuteNonQuery();
        }
        if (factura.Pagada is bool pagada)
        {
            GuardarCobro(transaccion, entorno, id, pagada, factura.Vencimiento);
        }
    }

    internal void GuardarCobro(int entorno, int factura, bool pagada, DateTime? vencimiento) =>
        EjecutarEnTransaccion(transaccion => GuardarCobro(transaccion, entorno, factura, pagada, vencimiento));

    private static int GuardarCobro(SqliteTransaction transaccion, int entorno, int factura, bool pagada, DateTime? vencimiento)
    {
        using var comando = CrearComando(transaccion, """
            INSERT INTO Cobros (EntornoId, FacturaId, Pagada, Vencimiento) VALUES ($e, $f, $p, $v)
            ON CONFLICT(EntornoId, FacturaId) DO UPDATE SET Pagada=excluded.Pagada, Vencimiento=excluded.Vencimiento
            """, ("e", entorno), ("f", factura), ("p", pagada), ("v", vencimiento?.Date.ToBinary()));
        return comando.ExecuteNonQuery();
    }

    private static int LeerNumero(SqliteCommand comando) => comando.ExecuteScalar() is long numero
        ? checked((int)numero) : throw new InvalidOperationException("El entorno ya no existe.");

    private void CambiarFila(string sql, params (string Nombre, object? Valor)[] parametros) =>
        EjecutarEnTransaccion(transaccion =>
        {
            using var comando = CrearComando(transaccion, sql, parametros);
            return comando.ExecuteNonQuery() == 1 ? 1 : throw new InvalidOperationException("El registro ya no existe.");
        });

    private static string? LeerTextoOpcional(SqliteDataReader lector, int columna) =>
        lector.IsDBNull(columna) ? null : lector.GetString(columna);

    private static void Leer(SqliteTransaction transaccion, string sql, Action<SqliteDataReader> fila)
    {
        using var comando = CrearComando(transaccion, sql);
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            fila(lector);
        }
    }

    private static SqliteCommand CrearComando(SqliteTransaction transaccion, string sql, params (string Nombre, object? Valor)[] parametros)
    {
        var comando = transaccion.Connection!.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
        {
            comando.Parameters.AddWithValue("$" + nombre, valor ?? DBNull.Value);
        }

        return comando;
    }

    private T EjecutarEnTransaccion<T>(Func<SqliteTransaction, T> accion, bool lectura = false)
    {
        using var conexion = new SqliteConnection(_conexion);
        conexion.Open();
        using var transaccion = conexion.BeginTransaction(deferred: lectura);
        var resultado = accion(transaccion);
        transaccion.Commit();
        return resultado;
    }
}
