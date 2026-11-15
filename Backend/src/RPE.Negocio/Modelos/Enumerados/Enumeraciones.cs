namespace RPE.Web.Modelos.Enumerados;

/// <summary>Estados disponibles para los usuarios del sistema.</summary>
public enum EstadoUsuario
{
    Activo,
    Inactivo,
    Bloqueado
}

/// <summary>Estados laborales de un empleado.</summary>
public enum EstadoEmpleado
{
    Activo = 1,
    Inactivo,
    Suspendido,
    Vacaciones,
    Retirado
}

/// <summary>Tipos de contrato laboral.</summary>
public enum TipoContrato
{
    TiempoIndefinido = 1,
    PlazoFijo,
    PorProyecto,
    Pasante
}

/// <summary>Tipos de jornada laboral.</summary>
public enum TipoJornada
{
    TiempoCompleto = 1,
    MedioTiempo,
    PorTurnos
}

/// <summary>Estado general de solicitudes y documentos.</summary>
public enum EstadoSolicitud
{
    Pendiente = 1,
    Aprobada,
    Rechazada,
    Cancelada
}

/// <summary>Tipos de movimiento de inventario.</summary>
public enum TipoMovimientoInventario
{
    Entrada = 1,
    Salida,
    Ajuste,
    Devolucion,
    Traslado
}

/// <summary>Estado de los documentos de compra/venta.</summary>
public enum EstadoDocumento
{
    Borrador = 1,
    Pendiente,
    Recibida,
    Completada,
    Anulada
}

/// <summary>Métodos de pago aceptados.</summary>
public enum MetodoPago
{
    Efectivo = 1,
    Tarjeta,
    Transferencia,
    Otro
}

/// <summary>Tipos de permiso/ausencia de un empleado.</summary>
public enum TipoPermisoEmpleado
{
    Personal = 1,
    CitaMedica,
    Emergencia,
    Incapacidad,
    AsuntosFamiliares,
    Otros
}

/// <summary>Estado de una caja.</summary>
public enum EstadoCaja
{
    Abierta = 1,
    Cerrada
}

/// <summary>Tipos de movimiento de caja.</summary>
public enum TipoMovimientoCaja
{
    Entrada = 1,
    Salida
}

/// <summary>Tipos de documento del expediente del empleado.</summary>
public enum TipoExpediente
{
    Contrato = 1,
    Documento,
    Certificacion,
    Evaluacion,
    Incapacidad,
    Otro
}

/// <summary>Tipos de notificación del sistema.</summary>
public enum TipoNotificacion
{
    Informacion = 1,
    Alerta,
    Exito,
    Error
}

/// <summary>Estado general de un registro (baja lógica).</summary>
public enum EstadoRegistro
{
    Activo = 1,
    Inactivo
}