using Microsoft.EntityFrameworkCore;
using RPE.Web.Modelos.Entidades;

namespace RPE.Web.Datos;

/// <summary>Contexto de base de datos del sistema RPE (relacional).</summary>
public class RpeContext : DbContext
{
    public RpeContext(DbContextOptions<RpeContext> opciones) : base(opciones)
    {
    }

    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<RolPermiso> RolesPermisos => Set<RolPermiso>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioPermiso> UsuariosPermisos => Set<UsuarioPermiso>();

    public DbSet<Empresa> Empresa => Set<Empresa>();
    public DbSet<Configuracion> Configuraciones => Set<Configuracion>();
    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();

    public DbSet<Departamento> Departamentos => Set<Departamento>();
    public DbSet<Puesto> Puestos => Set<Puesto>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<Horario> Horarios => Set<Horario>();
    public DbSet<Asistencia> Asistencias => Set<Asistencia>();
    public DbSet<PinEmpleado> PinesEmpleados => Set<PinEmpleado>();
    public DbSet<SolicitudVacacion> SolicitudesVacaciones => Set<SolicitudVacacion>();
    public DbSet<PermisoEmpleado> PermisosEmpleados => Set<PermisoEmpleado>();
    public DbSet<ExpedienteEmpleado> ExpedienteEmpleados => Set<ExpedienteEmpleado>();
    public DbSet<CambioSalarial> CambiosSalariales => Set<CambioSalarial>();
    public DbSet<CambioPuesto> CambiosPuesto => Set<CambioPuesto>();

    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Marca> Marcas => Set<Marca>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<InventarioFisico> InventariosFisicos => Set<InventarioFisico>();
    public DbSet<DetalleInventarioFisico> DetallesInventarioFisico => Set<DetalleInventarioFisico>();

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<DetalleCompra> DetallesCompra => Set<DetalleCompra>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();

    public DbSet<Caja> Cajas => Set<Caja>();
    public DbSet<MovimientoCaja> MovimientosCaja => Set<MovimientoCaja>();

    public DbSet<Auditoria> Auditorias => Set<Auditoria>();
    public DbSet<LogError> LogErrores => Set<LogError>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);

        // ------------------------------------------------------------------
        // Seguridad
        // ------------------------------------------------------------------
        modelo.Entity<Permiso>(e =>
        {
            e.ToTable("Permisos");
            e.HasIndex(x => x.Clave).IsUnique();
        });

        modelo.Entity<Rol>(e =>
        {
            e.ToTable("Roles");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        });

        modelo.Entity<RolPermiso>(e =>
        {
            e.ToTable("RolesPermisos");
            e.HasKey(x => new { x.RolId, x.PermisoId });
            e.HasOne(x => x.Rol).WithMany(r => r.Permisos).HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permiso).WithMany(p => p.Roles).HasForeignKey(x => x.PermisoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<Usuario>(e =>
        {
            e.ToTable("Usuarios");
            e.HasIndex(x => x.NombreUsuario).IsUnique();
            e.HasIndex(x => x.Correo).IsUnique();
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.EstadoRegistro).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Rol).WithMany(r => r.Usuarios).HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany(s => s.Usuarios).HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<UsuarioPermiso>(e =>
        {
            e.ToTable("UsuariosPermisos");
            e.HasKey(x => new { x.UsuarioId, x.PermisoId });
            e.HasOne(x => x.Usuario).WithMany(u => u.PermisosAdicionales).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permiso).WithMany(p => p.Usuarios).HasForeignKey(x => x.PermisoId).OnDelete(DeleteBehavior.Cascade);
        });

        // ------------------------------------------------------------------
        // Empresa / configuración
        // ------------------------------------------------------------------
        modelo.Entity<Empresa>(e => e.ToTable("Empresa"));
        modelo.Entity<Configuracion>(e =>
        {
            e.ToTable("Configuraciones");
            e.HasIndex(x => x.Clave).IsUnique();
        });
        modelo.Entity<Sucursal>(e =>
        {
            e.ToTable("Sucursales");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
        });
        modelo.Entity<Notificacion>(e =>
        {
            e.ToTable("Notificaciones");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Usuario).WithMany(u => u.Notificaciones).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        // ------------------------------------------------------------------
        // Recursos humanos
        // ------------------------------------------------------------------
        modelo.Entity<Departamento>(e =>
        {
            e.ToTable("Departamentos");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Responsable).WithMany().HasForeignKey(x => x.ResponsableId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<Puesto>(e =>
        {
            e.ToTable("Puestos");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Departamento).WithMany(d => d.Puestos).HasForeignKey(x => x.DepartamentoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Empleado>(e =>
        {
            e.ToTable("Empleados");
            e.Property(x => x.Genero).HasMaxLength(20);
            e.Property(x => x.EstadoCivil).HasMaxLength(20);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.TipoContrato).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Jornada).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.EstadoRegistro).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Departamento).WithMany(d => d.Empleados).HasForeignKey(x => x.DepartamentoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Puesto).WithMany(p => p.Empleados).HasForeignKey(x => x.PuestoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Supervisor).WithMany().HasForeignKey(x => x.SupervisorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Horario).WithMany(h => h.Empleados).HasForeignKey(x => x.HorarioId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<Horario>(e =>
        {
            e.ToTable("Horarios");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        });

        modelo.Entity<Asistencia>(e =>
        {
            e.ToTable("Asistencias");
            e.HasIndex(x => new { x.EmpleadoId, x.Fecha }).IsUnique();
            e.HasOne(x => x.Empleado).WithMany(emp => emp.Asistencias).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MarcadoPor).WithMany().HasForeignKey(x => x.MarcadoPorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<PinEmpleado>(e =>
        {
            e.ToTable("PinesEmpleados");
            e.HasIndex(x => x.EmpleadoId).IsUnique();
            e.HasOne(x => x.Empleado).WithMany().HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<SolicitudVacacion>(e =>
        {
            e.ToTable("SolicitudesVacaciones");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Empleado).WithMany(emp => emp.Vacaciones).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.UsuarioAprueba).WithMany().HasForeignKey(x => x.UsuarioApruebaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreadaPor).WithMany().HasForeignKey(x => x.CreadaPorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<PermisoEmpleado>(e =>
        {
            e.ToTable("PermisosEmpleados");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Empleado).WithMany(emp => emp.Permisos).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.UsuarioAprueba).WithMany().HasForeignKey(x => x.UsuarioApruebaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreadaPor).WithMany().HasForeignKey(x => x.CreadaPorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<ExpedienteEmpleado>(e =>
        {
            e.ToTable("ExpedienteEmpleados");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
            e.HasOne(x => x.Empleado).WithMany(emp => emp.Expediente).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.UsuarioRegistra).WithMany().HasForeignKey(x => x.UsuarioRegistraId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<CambioSalarial>(e =>
        {
            e.ToTable("CambiosSalariales");
            e.HasOne(x => x.Empleado).WithMany(emp => emp.CambiosSalariales).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<CambioPuesto>(e =>
        {
            e.ToTable("CambiosPuesto");
            e.HasOne(x => x.Empleado).WithMany(emp => emp.CambiosPuesto).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PuestoAnterior).WithMany().HasForeignKey(x => x.PuestoAnteriorId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.PuestoNuevo).WithMany().HasForeignKey(x => x.PuestoNuevoId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.DepartamentoAnterior).WithMany().HasForeignKey(x => x.DepartamentoAnteriorId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.DepartamentoNuevo).WithMany().HasForeignKey(x => x.DepartamentoNuevoId).OnDelete(DeleteBehavior.SetNull);
        });

        // ------------------------------------------------------------------
        // Inventario
        // ------------------------------------------------------------------
        modelo.Entity<Categoria>(e =>
        {
            e.ToTable("Categorias");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelo.Entity<Marca>(e =>
        {
            e.ToTable("Marcas");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelo.Entity<UnidadMedida>(e =>
        {
            e.ToTable("UnidadesMedida");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelo.Entity<Proveedor>(e =>
        {
            e.ToTable("Proveedores");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelo.Entity<Producto>(e =>
        {
            e.ToTable("Productos");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.CodigoBarras);
            e.HasOne(x => x.Categoria).WithMany(c => c.Productos).HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Marca).WithMany(m => m.Productos).HasForeignKey(x => x.MarcaId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Proveedor).WithMany(p => p.Productos).HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.UnidadMedida).WithMany(u => u.Productos).HasForeignKey(x => x.UnidadMedidaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany().HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<MovimientoInventario>(e =>
        {
            e.ToTable("MovimientosInventario");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Producto).WithMany(p => p.Movimientos).HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany().HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<InventarioFisico>(e =>
        {
            e.ToTable("InventariosFisicos");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AutorizadoPor).WithMany().HasForeignKey(x => x.AutorizadoPorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<DetalleInventarioFisico>(e =>
        {
            e.ToTable("DetallesInventarioFisico");
            e.HasOne(x => x.InventarioFisico).WithMany(i => i.Detalles).HasForeignKey(x => x.InventarioFisicoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
        });

        // ------------------------------------------------------------------
        // Compras
        // ------------------------------------------------------------------
        modelo.Entity<Compra>(e =>
        {
            e.ToTable("Compras");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.MetodoPago).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Proveedor).WithMany(p => p.Compras).HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AnuladaPor).WithMany().HasForeignKey(x => x.AnuladaPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany().HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<DetalleCompra>(e =>
        {
            e.ToTable("DetallesCompra");
            e.HasOne(x => x.Compra).WithMany(c => c.Detalles).HasForeignKey(x => x.CompraId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Producto).WithMany(p => p.DetallesCompra).HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
        });

        // ------------------------------------------------------------------
        // Ventas
        // ------------------------------------------------------------------
        modelo.Entity<Cliente>(e =>
        {
            e.ToTable("Clientes");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelo.Entity<Venta>(e =>
        {
            e.ToTable("Ventas");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.MetodoPago).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Cliente).WithMany(c => c.Ventas).HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AnuladaPor).WithMany().HasForeignKey(x => x.AnuladaPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caja).WithMany(c => c.Ventas).HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Sucursal).WithMany().HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<DetalleVenta>(e =>
        {
            e.ToTable("DetallesVenta");
            e.HasOne(x => x.Venta).WithMany(v => v.Detalles).HasForeignKey(x => x.VentaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Producto).WithMany(p => p.DetallesVenta).HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
        });

        // ------------------------------------------------------------------
        // Caja
        // ------------------------------------------------------------------
        modelo.Entity<Caja>(e =>
        {
            e.ToTable("Cajas");
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany().HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.SetNull);
        });

        modelo.Entity<MovimientoCaja>(e =>
        {
            e.ToTable("MovimientosCaja");
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Caja).WithMany(c => c.Movimientos).HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        // ------------------------------------------------------------------
        // Auditoría
        // ------------------------------------------------------------------
        modelo.Entity<Auditoria>(e =>
        {
            e.ToTable("Auditoria");
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Fecha);
        });

        modelo.Entity<LogError>(e =>
        {
            e.ToTable("LogErrores");
            e.HasIndex(x => x.Fecha);
        });

        // Convierte todos los decimales a precisión 18,2.
        foreach (var propiedad in modelo.Model.GetEntityTypes()
                     .SelectMany(t => t.GetProperties())
                     .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
        {
            propiedad.SetPrecision(18);
            propiedad.SetScale(2);
        }
    }
}