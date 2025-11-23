namespace Simafich2.Models
{
    public class Cliente
    {
        public int Id { get; set; }
        public required string Nombre { get; set; }
        public required string Telefono1 { get; set; }
        public string? Telefono2 { get; set; }
        public string? Email { get; set; }
        public required string Direccion { get; set; }
        public required string NIF { get; set; }
    }

    public class Factura
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public DateTime FechaEntrada { get; set; }
        public DateTime FechaSalida { get; set; }
        public required string NumeroAlbaran { get; set; }
        public required string Nombre { get; set; }
        public required string Direccion { get; set; }
        public required string Telefono1 { get; set; }
        public string? Telefono2 { get; set; }
        public required string NIF { get; set; }
        public string? Marca { get; set; }
        public required string Modelo { get; set; }
        public required string SintomasObservados { get; set; }
        public decimal ManoObra { get; set; }
        public decimal Material { get; set; }
        public List<LineaFactura> Lineas { get; set; } = new();
        public decimal Subtotal => ManoObra + Material + Lineas.Sum(l => l.Precio * l.Cantidad);
        public decimal IVA => Subtotal * 0.21m;
        public decimal Total => Subtotal + IVA;
        public string? Notas { get; set; }
    }

    public class LineaFactura
    {
        public string? Descripcion { get; set; }
        public int Cantidad { get; set; }
        public decimal Precio { get; set; }
    }

    public class Entorno
    {
        public int Id { get; set; }
        public required string Nombre { get; set; }
        public List<Cliente> Clientes { get; set; } = new();
        public List<Factura> Facturas { get; set; } = new();
    }
}
