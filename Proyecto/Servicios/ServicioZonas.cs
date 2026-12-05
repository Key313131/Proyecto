using Proyecto.Domain;
using Proyecto.Exceptions;
using Proyecto.Infraestructure;

namespace Proyecto.Servicios
{
    internal class ServicioZonas
    {
        private readonly RepositoryZona _zonas;

        public ServicioZonas()
        {
            _zonas = RepositoryZona.GetInstance();
            RepositorySensor.GetInstance();
        }

        public IEnumerable<ZonaVerde> Todas()
        {
            return _zonas.GetAll();
        }

        public IEnumerable<ZonaVerde> Activas()
        {
            return _zonas.GetAll().Where(z => z.Activo);
        }

        public bool HayActivas()
        {
            return Activas().Any();
        }

        public IEnumerable<ZonaVerde> ParaSensor(Sensor? sensorExistente)
        {
            return _zonas.GetAll().Where(z => z.Activo || (sensorExistente != null && z.Id == sensorExistente.ZonaId));
        }

        public ZonaVerde? Buscar(long id)
        {
            return _zonas.GetById(id);
        }

        public string Nombre(long id)
        {
            return _zonas.GetById(id)?.Nombre ?? "(sin zona)";
        }

        public long SiguienteId()
        {
            return _zonas.SiguienteId();
        }

        public void Guardar(ZonaVerde zona)
        {
            if (_zonas.Exists(zona.Id))
            {
                _zonas.Update(zona);
            }
            else
            {
                _zonas.Add(zona);
            }
            _zonas.Commit();
        }

        public ZonaVerde Desactivar(long id)
        {
            ZonaVerde zona = _zonas.GetById(id) ?? throw new DomainExceptions($"No existe la zona {id}.");
            ZonaVerde inactiva = zona.ConEstado(false);
            _zonas.Update(inactiva);
            _zonas.Commit();
            return inactiva;
        }
    }
}
