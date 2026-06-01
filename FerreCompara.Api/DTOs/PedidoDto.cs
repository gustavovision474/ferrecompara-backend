namespace FerreCompara.Api.DTOs
{
    // ─── REQUEST: lo que envía el cliente al hacer el pedido ───────────────────

    public class CrearPedidoDto
    {
        public int TiendaId { get; set; }
        public string TipoVenta { get; set; } = "contado";   // contado | credito
        public bool EsMayorista { get; set; } = false;
        public string? Notas { get; set; }
        public List<PedidoItemDto> Items { get; set; } = new();
    }

    public class PedidoItemDto
    {
        public int ProductoId { get; set; }
        public string NombreProducto { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal DescuentoPct { get; set; }   // porcentaje 0-100
    }

    // ─── RESPONSE: lo que devuelve el API después de crear el pedido ───────────

    public class PedidoResponseDto
    {
        public long PedidoId { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal Descuento { get; set; }
        public decimal Iva { get; set; }
        public decimal Total { get; set; }
        public DateTime CreadoEn { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    // ─── LISTADO de pedidos (para la tienda y para el cliente) ─────────────────

    public class PedidoListItemDto
    {
        public long Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string TipoVenta { get; set; } = string.Empty;
        public bool EsMayorista { get; set; }
        public decimal Total { get; set; }
        public int CantidadItems { get; set; }
        public DateTime CreadoEn { get; set; }
        public string? NombreCliente { get; set; }
        public List<PedidoItemDetalleDto> Items { get; set; } = new();
    }

    public class PedidoItemDetalleDto
    {
        public string NombreProducto { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal DescuentoPct { get; set; }
        public decimal Total { get; set; }
    }

    // ─── Cambio de estado (tienda actualiza el pedido) ─────────────────────────

    public class ActualizarEstadoPedidoDto
    {
        /// <summary>pendiente | confirmado | en_proceso | entregado | cancelado</summary>
        public string Estado { get; set; } = string.Empty;
    }
}
