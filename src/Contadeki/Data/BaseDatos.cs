using Microsoft.Data.Sqlite;
using Contadeki.Models;

namespace Contadeki.Data;

internal sealed class BaseDatos(string ruta)
{
    internal static string RutaPredeterminada =>
        ResolverRuta(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    internal static string ResolverRuta(string carpetaLocal)
    {
        var actual = Path.Combine(carpetaLocal, "Contadeki", "contadeki.db");
        var anterior = Path.Combine(carpetaLocal, "Simafich", "simafich.db");
        return !File.Exists(actual) && File.Exists(anterior) ? anterior : actual;
    }

    private readonly string _conexion = new SqliteConnectionStringBuilder
    {
        DataSource = ruta, ForeignKeys = true, Pooling = false, DefaultTimeout = 5
    }.ToString();

    internal void Inicializar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
        EnTransaccion(tx =>
        {
            using var version = Comando(tx, "PRAGMA user_version");
            switch ((long)version.ExecuteScalar()!)
            {
                case 3: return 0;
                case 2:
                    AgregarConfiguracion(tx);
                    return 0;
                case 1:
                    AgregarDatosFacturacion(tx);
                    AgregarConfiguracion(tx);
                    return 0;
                case 0: break;
                default: throw new InvalidDataException("Versión de la base de datos incompatible.");
            }

            using var esquema = Comando(tx, """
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
            AgregarDatosFacturacion(tx);
            AgregarConfiguracion(tx);
            return 0;
        });
    }

    private static void AgregarDatosFacturacion(SqliteTransaction tx)
    {
        using var cmd = Comando(tx, """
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
        cmd.ExecuteNonQuery();
    }

    private static void AgregarConfiguracion(SqliteTransaction tx)
    {
        using var cmd = Comando(tx, """
            ALTER TABLE Entornos ADD COLUMN Logo BLOB;
            CREATE TABLE Configuracion (Id INTEGER PRIMARY KEY CHECK(Id=1), Tema INTEGER NOT NULL);
            INSERT INTO Configuracion VALUES (1, $sistema);
            PRAGMA user_version=3;
            """, ("sistema", (int)SystemColorMode.System));
        cmd.ExecuteNonQuery();
    }

    internal SystemColorMode LeerTema() => EnTransaccion(tx =>
    {
        using var cmd = Comando(tx, "SELECT Tema FROM Configuracion WHERE Id=1");
        return (SystemColorMode)Convert.ToInt32(cmd.ExecuteScalar());
    }, lectura: true);

    internal void GuardarConfiguracion(SystemColorMode tema, int? entornoModificado, byte[]? logo) =>
        EnTransaccion(tx =>
        {
            if (entornoModificado is int id)
            {
                using var cambio = Comando(tx, "UPDATE Entornos SET Logo=$logo WHERE Id=$id", ("id", id), ("logo", logo));
                if (cambio.ExecuteNonQuery() != 1) throw new InvalidOperationException("El entorno ya no existe.");
            }
            using var cmd = Comando(tx, "UPDATE Configuracion SET Tema=$tema WHERE Id=1", ("tema", (int)tema));
            return cmd.ExecuteNonQuery();
        });

    internal Entorno[] Cargar() => EnTransaccion(tx =>
    {
        var entornos = new Dictionary<int, Entorno>();
        Leer(tx, "SELECT Id, Nombre, Logo FROM Entornos ORDER BY Id", r =>
        {
            var entorno = new Entorno { Id = r.GetInt32(0), Nombre = r.GetString(1), Logo = r.IsDBNull(2) ? null : (byte[])r[2] };
            entornos.Add(entorno.Id, entorno);
        });
        Leer(tx, """
            SELECT EntornoId, Id, Nombre, Telefono1, Telefono2, Email, Direccion, NIF
            FROM Clientes ORDER BY EntornoId, Id
            """, r => entornos[r.GetInt32(0)].Clientes.Add(new Cliente
        {
            Id = r.GetInt32(1), Nombre = r.GetString(2), Telefono1 = r.GetString(3),
            Telefono2 = TextoOpcional(r, 4), Email = TextoOpcional(r, 5), Direccion = r.GetString(6), NIF = r.GetString(7)
        }));
        var lineas = new Dictionary<(int Entorno, int Factura), List<LineaFactura>>();
        Leer(tx, """
            SELECT f.EntornoId, Id, ClienteId, FechaEntrada, FechaSalida, NumeroAlbaran, Nombre, Direccion,
                   Telefono1, Telefono2, NIF, Marca, Modelo, SintomasObservados, ManoObra, Material, Notas,
                   c.Pagada, c.Vencimiento, Emisor, NifEmisor, DireccionEmisor, FormaPago, Iban
            FROM Facturas f LEFT JOIN Cobros c ON c.EntornoId=f.EntornoId AND c.FacturaId=f.Id
            ORDER BY f.EntornoId, Id
            """, r =>
        {
            var conceptos = new List<LineaFactura>();
            lineas.Add((r.GetInt32(0), r.GetInt32(1)), conceptos);
            entornos[r.GetInt32(0)].Facturas.Add(new Factura
            {
                Id = r.GetInt32(1), ClienteId = r.GetInt32(2), FechaEntrada = DateTime.FromBinary(r.GetInt64(3)),
                FechaSalida = DateTime.FromBinary(r.GetInt64(4)), NumeroAlbaran = r.GetString(5),
                Nombre = r.GetString(6), Direccion = r.GetString(7), Telefono1 = r.GetString(8),
                Telefono2 = TextoOpcional(r, 9), NIF = r.GetString(10), Marca = TextoOpcional(r, 11),
                Modelo = r.GetString(12), SintomasObservados = r.GetString(13), ManoObra = r.GetDecimal(14),
                Material = r.GetDecimal(15), Notas = TextoOpcional(r, 16), Lineas = conceptos,
                Pagada = r.IsDBNull(17) ? null : r.GetBoolean(17),
                Vencimiento = r.IsDBNull(18) ? null : DateTime.FromBinary(r.GetInt64(18)),
                Emisor = TextoOpcional(r, 19), NifEmisor = TextoOpcional(r, 20), DireccionEmisor = TextoOpcional(r, 21),
                FormaPago = TextoOpcional(r, 22), Iban = TextoOpcional(r, 23)
            });
        });
        Leer(tx, """
            SELECT EntornoId, FacturaId, Descripcion, Cantidad, Precio FROM LineasFactura
            ORDER BY EntornoId, FacturaId, Posicion
            """, r => lineas[(r.GetInt32(0), r.GetInt32(1))].Add(new LineaFactura
        {
            Descripcion = TextoOpcional(r, 2), Cantidad = r.GetInt32(3), Precio = r.GetDecimal(4)
        }));
        return entornos.Values.ToArray();
    }, lectura: true);

    internal int CrearEntorno(string nombre) => EnTransaccion(tx =>
    {
        using var cmd = Comando(tx, "INSERT INTO Entornos (Nombre) VALUES ($nombre) RETURNING Id", ("nombre", nombre));
        return checked((int)(long)cmd.ExecuteScalar()!);
    });

    internal void RenombrarEntorno(int id, string nombre) =>
        CambiarFila("UPDATE Entornos SET Nombre=$nombre WHERE Id=$id", ("id", id), ("nombre", nombre));

    internal void EliminarEntorno(int id) => CambiarFila("DELETE FROM Entornos WHERE Id=$id", ("id", id));

    internal void EliminarCliente(int entorno, int id) =>
        CambiarFila("DELETE FROM Clientes WHERE EntornoId=$entorno AND Id=$id", ("entorno", entorno), ("id", id));

    internal void EliminarFactura(int entorno, int id) =>
        CambiarFila("DELETE FROM Facturas WHERE EntornoId=$entorno AND Id=$id", ("entorno", entorno), ("id", id));

    internal int CrearCliente(int entorno, Cliente cliente) => EnTransaccion(tx =>
    {
        using var numero = Comando(tx, """
            UPDATE Entornos SET UltimoCliente=UltimoCliente+1 WHERE Id=$entorno RETURNING UltimoCliente
            """, ("entorno", entorno));
        var id = LeerNumero(numero);
        InsertarCliente(tx, entorno, id, cliente);
        return id;
    });

    private static void InsertarCliente(SqliteTransaction tx, int entorno, int id, Cliente c)
    {
        using var cmd = Comando(tx, """
            INSERT INTO Clientes (EntornoId, Id, Nombre, Telefono1, Telefono2, Email, Direccion, NIF)
            VALUES ($entorno, $id, $nombre, $tel1, $tel2, $email, $direccion, $nif)
            """, ("entorno", entorno), ("id", id), ("nombre", c.Nombre), ("tel1", c.Telefono1),
            ("tel2", c.Telefono2), ("email", c.Email), ("direccion", c.Direccion), ("nif", c.NIF));
        cmd.ExecuteNonQuery();
    }

    internal int CrearFactura(int entorno, Factura factura) => EnTransaccion(tx =>
    {
        using var numero = Comando(tx, """
            UPDATE Entornos SET UltimaFactura=UltimaFactura+1 WHERE Id=$entorno RETURNING UltimaFactura
            """, ("entorno", entorno));
        var id = LeerNumero(numero);
        InsertarFactura(tx, entorno, id, factura);
        return id;
    });

    private static void InsertarFactura(SqliteTransaction tx, int entorno, int id, Factura f)
    {
        using var cmd = Comando(tx, """
            INSERT INTO Facturas (EntornoId, Id, ClienteId, FechaEntrada, FechaSalida, NumeroAlbaran, Nombre,
                Direccion, Telefono1, Telefono2, NIF, Marca, Modelo, SintomasObservados, ManoObra, Material, Notas,
                Emisor, NifEmisor, DireccionEmisor, FormaPago, Iban)
            VALUES ($entorno, $id, $cliente, $entrada, $salida, $albaran, $nombre, $direccion, $tel1, $tel2,
                $nif, $marca, $modelo, $sintomas, $manoObra, $material, $notas, $emisor, $nifEmisor, $direccionEmisor, $formaPago, $iban)
            """, ("entorno", entorno), ("id", id), ("cliente", f.ClienteId), ("entrada", f.FechaEntrada.ToBinary()),
            ("salida", f.FechaSalida.ToBinary()), ("albaran", f.NumeroAlbaran), ("nombre", f.Nombre),
            ("direccion", f.Direccion), ("tel1", f.Telefono1), ("tel2", f.Telefono2), ("nif", f.NIF),
            ("marca", f.Marca), ("modelo", f.Modelo), ("sintomas", f.SintomasObservados),
            ("manoObra", f.ManoObra), ("material", f.Material), ("notas", f.Notas),
            ("emisor", f.Emisor), ("nifEmisor", f.NifEmisor), ("direccionEmisor", f.DireccionEmisor),
            ("formaPago", f.FormaPago), ("iban", f.Iban));
        cmd.ExecuteNonQuery();
        for (var i = 0; i < f.Lineas.Count; i++)
        {
            var linea = f.Lineas[i];
            using var concepto = Comando(tx, """
                INSERT INTO LineasFactura (EntornoId, FacturaId, Posicion, Descripcion, Cantidad, Precio)
                VALUES ($entorno, $id, $posicion, $descripcion, $cantidad, $precio)
                """, ("entorno", entorno), ("id", id), ("posicion", i), ("descripcion", linea.Descripcion),
                ("cantidad", linea.Cantidad), ("precio", linea.Precio));
            concepto.ExecuteNonQuery();
        }
        if (f.Pagada is bool pagada) GuardarCobro(tx, entorno, id, pagada, f.Vencimiento);
    }

    internal void GuardarCobro(int entorno, int factura, bool pagada, DateTime? vencimiento) =>
        EnTransaccion(tx => GuardarCobro(tx, entorno, factura, pagada, vencimiento));

    private static int GuardarCobro(SqliteTransaction tx, int entorno, int factura, bool pagada, DateTime? vencimiento)
    {
        using var cmd = Comando(tx, """
            INSERT INTO Cobros (EntornoId, FacturaId, Pagada, Vencimiento) VALUES ($e, $f, $p, $v)
            ON CONFLICT(EntornoId, FacturaId) DO UPDATE SET Pagada=excluded.Pagada, Vencimiento=excluded.Vencimiento
            """, ("e", entorno), ("f", factura), ("p", pagada), ("v", vencimiento?.Date.ToBinary()));
        return cmd.ExecuteNonQuery();
    }

    private static int LeerNumero(SqliteCommand cmd) => cmd.ExecuteScalar() is long numero
        ? checked((int)numero) : throw new InvalidOperationException("El entorno ya no existe.");

    private void CambiarFila(string sql, params (string Nombre, object? Valor)[] parametros) =>
        EnTransaccion(tx =>
        {
            using var cmd = Comando(tx, sql, parametros);
            return cmd.ExecuteNonQuery() == 1 ? 1 : throw new InvalidOperationException("El registro ya no existe.");
        });

    private static string? TextoOpcional(SqliteDataReader r, int columna) =>
        r.IsDBNull(columna) ? null : r.GetString(columna);

    private static void Leer(SqliteTransaction tx, string sql, Action<SqliteDataReader> fila)
    {
        using var cmd = Comando(tx, sql);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) fila(reader);
    }

    private static SqliteCommand Comando(SqliteTransaction tx, string sql, params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = tx.Connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue("$" + nombre, valor ?? DBNull.Value);
        return cmd;
    }

    private T EnTransaccion<T>(Func<SqliteTransaction, T> accion, bool lectura = false)
    {
        using var conexion = new SqliteConnection(_conexion);
        conexion.Open();
        using var tx = conexion.BeginTransaction(deferred: lectura);
        var resultado = accion(tx);
        tx.Commit();
        return resultado;
    }
}
