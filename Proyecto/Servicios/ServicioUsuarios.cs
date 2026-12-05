using Proyecto.Domain;
using Proyecto.Exceptions;
using Proyecto.Infraestructure;

namespace Proyecto.Servicios
{
    internal class ServicioUsuarios
    {
        private readonly RepositoryUsuario _usuarios;

        public ServicioUsuarios()
        {
            _usuarios = RepositoryUsuario.GetInstance();
        }

        public bool HayUsuarios()
        {
            return _usuarios.GetAll().Any();
        }

        public Usuario CrearAdministrador(string nombre, string contrasena)
        {
            if (HayUsuarios())
            {
                throw new DomainExceptions("El administrador ya fue creado. Inicie sesión.");
            }

            Usuario admin = Usuario.Nuevo(_usuarios.SiguienteId(), nombre, contrasena, esAdmin: true);
            Guardar(admin);
            SesionActual.Iniciar(admin);
            return admin;
        }

        public Usuario IniciarSesion(string nombre, string contrasena)
        {
            Usuario? usuario = _usuarios.GetByNombre(nombre);

            if (usuario == null || !usuario.ContrasenaCorrecta(contrasena))
            {
                throw new DomainExceptions("Usuario o contraseña incorrectos.");
            }

            SesionActual.Iniciar(usuario);
            return usuario;
        }

        public Usuario Registrar(string nombre, string contrasena)
        {
            if (!SesionActual.EsAdmin)
            {
                throw new DomainExceptions("Solo el administrador puede registrar usuarios.");
            }

            Usuario nuevo = Usuario.Nuevo(_usuarios.SiguienteId(), nombre, contrasena, esAdmin: false);
            Guardar(nuevo);
            return nuevo;
        }

        private void Guardar(Usuario usuario)
        {
            _usuarios.Add(usuario);
            try
            {
                _usuarios.Commit();
            }
            catch
            {
                _usuarios.Delete(usuario.Id);
                throw;
            }
        }
    }
}
