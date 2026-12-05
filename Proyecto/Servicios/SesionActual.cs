using Proyecto.Domain;

namespace Proyecto.Servicios
{
    internal static class SesionActual
    {
        public static Usuario? Usuario { get; private set; }

        public static bool EsAdmin => Usuario?.EsAdmin == true;

        public static void Iniciar(Usuario usuario)
        {
            Usuario = usuario;
        }

        public static void Cerrar()
        {
            Usuario = null;
        }
    }
}
