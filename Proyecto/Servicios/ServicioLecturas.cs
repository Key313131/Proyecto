using Proyecto.Algorithms;
using Proyecto.Domain;
using Proyecto.Infraestructure;

namespace Proyecto.Servicios
{
    internal class ServicioLecturas
    {
        private readonly RepositoryLectura _lecturas;

        public ServicioLecturas()
        {
            _lecturas = RepositoryLectura.GetInstance();
        }

        public int Total()
        {
            return _lecturas.GetAll().Count();
        }

        public DateTime? UltimaFecha()
        {
            return _lecturas.UltimaFecha();
        }

        public Lectura? UltimaDe(long sensorId)
        {
            return _lecturas.UltimaDe(sensorId);
        }

        public Task<ResultadoConsulta> ConsultarAsync(FiltroConsulta filtro)
        {
            Lectura[] copia = Copiar();
            return Task.Run(() => ConsultaLecturas.Ejecutar(copia, filtro));
        }

        public Task<ResultadoConsulta> BuscarPorIdAsync(long id)
        {
            Lectura[] copia = Copiar();
            return Task.Run(() => ConsultaLecturas.BuscarPorId(copia, id));
        }

        private Lectura[] Copiar()
        {
            return _lecturas.GetAll().ToArray();
        }
    }
}
