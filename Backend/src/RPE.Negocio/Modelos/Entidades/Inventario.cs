using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Producto o artículo de la organización.</summary>
public class Producto
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [MaxLength(40)]
    public string SKU { get; set; } = string.Empty;

    [MaxLength(40)]
    public string CodigoBarras { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;

    public int? MarcaId { get; set; }
    public Marca? Marca { get; set; }

    public int? ProveedorId { get; set; }
    public Proveedor? Proveedor { get; set; }

    public decimal PrecioCompra { get; set; }

    public decimal PrecioVenta { get; set; }

    public decimal Existencia { get; set; }

    public decimal StockMinimo { get; set; }

    public decimal StockMaximo { get; set; }

    public int UnidadMedidaId { get; set; }
    public UnidadMedida UnidadMedida { get; set; } = null!;

    [MaxLength(250)]
    public string Foto { get; set; } = string.Empty;

    /// <summary>Un producto inactivo no puede venderse (regla de negocio).</summary>
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    /// <summary>Sucursal a la que pertenece el inventario del producto.</summary>
    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public ICollection<MovimientoInventario> Movimientos { get; set; } = new List<MovimientoInventario>();
    public ICollection<DetalleVenta> DetallesVenta { get; set; } = new List<DetalleVenta>();
    public ICollection<DetalleCompra> DetallesCompra { get; set; } = new List<DetalleCompra>();
}

/// <summary>Movimiento de inventario; cada movimiento conserva historial.</summary>
public class MovimientoInventario
{
    public int Id { get; set; }

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public TipoMovimientoInventario Tipo { get; set; }

    public decimal Cantidad { get; set; }

    public decimal ExistenciaAnterior { get; set; }

    public decimal ExistenciaPosterior { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    [MaxLength(300)]
    public string Motivo { get; set; } = string.Empty;

    /// <summary>Documento relacionado (factura, orden...).</summary>
    [MaxLength(30)]
    public string DocumentoRelacionado { get; set; } = string.Empty;

    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }
}

/// <summary>Conteo físico de inventario.</summary>
public class InventarioFisico
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    public DateTime Fecha { get; set; } = DateTime.Now;

    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Pendiente;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    [MaxLength(300)]
    public string Observaciones { get; set; } = string.Empty;

    public int? AutorizadoPorId { get; set; }
    public Usuario? AutorizadoPor { get; set; }

    public DateTime? FechaAutorizacion { get; set; }

    public ICollection<DetalleInventarioFisico> Detalles { get; set; } = new List<DetalleInventarioFisico>();
}

/// <summary>Detalle de un conteo físico: comparación sistema vs físico.</summary>
public class DetalleInventarioFisico
{
    public int Id { get; set; }

    public int InventarioFisicoId { get; set; }
    public InventarioFisico InventarioFisico { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public decimal CantidadSistema { get; set; }

    public decimal CantidadFisica { get; set; }

    public decimal Diferencia => CantidadFisica - CantidadSistema;
}