using Proyecto.Contracts;
using Proyecto.Exceptions;
using Proyecto.Tools;

namespace Proyecto.Domain
{
    internal class Usuario : EntidadBase, IFactory<Usuario>, ISerialize<Usuario>
    {
        public const int LargoMinimo = 8;
        public const int LargoMaximoNombre = 30;

        private string _nombre = "";

        public string Nombre
        {
            get => _nombre;
            set
            {
                string nombre = (value ?? "").Trim();
                if (nombre.Length < LargoMinimo || nombre.Length > LargoMaximoNombre)
                {
                    throw new DomainExceptions($"El usuario debe tener entre {LargoMinimo} y {LargoMaximoNombre} caracteres.");
                }
                if (!nombre.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_'))
                {
                    throw new DomainExceptions("El usuario solo puede tener letras, números, punto, guion y guion bajo.");
                }
                _nombre = nombre;
            }
        }

        public byte[] Hash { get; private set; } = Array.Empty<byte>();
        public byte[] Sal { get; private set; } = Array.Empty<byte>();
        public bool EsAdmin { get; private set; }

        private Usuario() { }

        public static Usuario Create()
        {
            return new Usuario();
        }

        public static Usuario Create(string text)
        {
            return Deserialize(text);
        }

        public static Usuario Nuevo(long id, string nombre, string contrasena, bool esAdmin)
        {
            if (string.IsNullOrEmpty(contrasena) || contrasena.Length < LargoMinimo)
            {
                throw new DomainExceptions($"La contraseña debe tener al menos {LargoMinimo} caracteres.");
            }

            (byte[] hash, byte[] sal) = Contrasenas.Crear(contrasena);
            return Create(id, nombre, hash, sal, esAdmin);
        }

        public static Usuario Create(long id, string nombre, byte[] hash, byte[] sal, bool esAdmin)
        {
            return new Usuario
            {
                Id = id,
                Nombre = nombre,
                Hash = hash,
                Sal = sal,
                EsAdmin = esAdmin
            };
        }

        public bool ContrasenaCorrecta(string contrasena)
        {
            return Contrasenas.Verificar(contrasena, Hash, Sal);
        }

        private const int campos = 5;

        public static string Serialize(Usuario usuario)
        {
            return Csv.Unir(usuario.Id, usuario.Nombre, Convert.ToBase64String(usuario.Hash),
                Convert.ToBase64String(usuario.Sal), usuario.EsAdmin);
        }

        public static Usuario Deserialize(string text)
        {
            string[] partes = Csv.Partir(text, campos);
            try
            {
                return Create(
                    Csv.Long(partes[0]),
                    partes[1],
                    Convert.FromBase64String(partes[2]),
                    Convert.FromBase64String(partes[3]),
                    Csv.Bool(partes[4]));
            }
            catch (Exception ex) when (
                ex is FormatException or OverflowException
                or ArgumentException or DomainExceptions)
            {
                throw new DatosCorruptosException("No se pudo leer el usuario", text, ex);
            }
        }

        public override string ToString()
        {
            return EsAdmin ? $"{Nombre} (administrador)" : Nombre;
        }
    }
}
