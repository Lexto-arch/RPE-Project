using RPE.Web.Modelos.Entidades;

namespace RPE.Escritorio.Servicios;

public static class Sesion
{
    public static Usuario? Usuario { get; set; }

    public static List<string> Permisos { get; } = new();

    public static int UsuarioId => Usuario?.Id ?? 0;

    public static string NombreUsuario => Usuario?.NombreUsuario ?? "";

    public static bool EsSuperadministrador => Usuario?.EsSuperadministrador ?? false;

    public static string NombreCompleto => Usuario == null ? "" : $"{Usuario.Nombres} {Usuario.Apellidos}".Trim();

    public static bool TieneAlgunPermiso(params string[] claves)
    {
        if (EsSuperadministrador)
        {
            return true;
        }

        if (claves.Length == 0)
        {
            return true;
        }

        return Permisos.Intersect(claves, StringComparer.OrdinalIgnoreCase).Any();
    }

    public static bool TienePermiso(string clave)
        => TieneAlgunPermiso(clave);
}