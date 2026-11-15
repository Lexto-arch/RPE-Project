using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;

namespace RPE.Escritorio.Servicios;

public static class Auditor
{
    public static async Task RegistrarAsync(string accion, string modulo, string entidad, int? registroId, string detalle)
    {
        using var db = BaseDatos.Crear();
        db.Auditorias.Add(new Auditoria
        {
            UsuarioId = Sesion.UsuarioId,
            NombreUsuario = Sesion.NombreUsuario,
            Accion = accion,
            Modulo = modulo,
            Entidad = entidad,
            RegistroId = registroId,
            Detalle = detalle,
            IP = Autenticacion.Origen,
            Fecha = DateTime.Now
        });
        await db.SaveChangesAsync();
    }
}