using Proyecto.Domain;
using System.Diagnostics;

namespace Proyecto.Algorithms
{
    internal class FiltroConsulta
    {
        public long? SensorId { get; init; }
        public DateTime? Desde { get; init; }
        public DateTime? Hasta { get; init; }
        public CriterioOrden Criterio { get; init; } = CriterioOrden.Fecha;
        public bool Descendente { get; init; }
    }

    internal class ResultadoConsulta
    {
        public Lectura[] Lecturas { get; set; } = Array.Empty<Lectura>();
        public double Milisegundos { get; set; }
    }

    internal static class ConsultaLecturas
    {
        public static readonly Comparison<Lectura> PorFecha = (a, b) =>
        {
            int resultado = a.FechaHora.CompareTo(b.FechaHora);
            if (resultado != 0)
            {
                return resultado;
            }
            return a.Id.CompareTo(b.Id);
        };

        public static readonly Comparison<Lectura> PorId = (a, b) => a.Id.CompareTo(b.Id);

        public static Comparison<Lectura> Comparador(CriterioOrden criterio)
        {
            return criterio switch
            {
                CriterioOrden.Valor => (a, b) => a.Valor.CompareTo(b.Valor),
                CriterioOrden.Sensor => (a, b) => a.SensorId.CompareTo(b.SensorId),
                _ => PorFecha
            };
        }

        public static ResultadoConsulta Ejecutar(Lectura[] copia, FiltroConsulta filtro)
        {
            Stopwatch total = Stopwatch.StartNew();
            int n = copia.Length;

            if (!Ordenamiento.EstaOrdenado(copia, PorFecha))
            {
                Ordenamiento.MergeSort(copia, PorFecha);
            }

            int inicio = 0;
            int fin = n;
            if (filtro.Desde != null)
            {
                DateTime desde = filtro.Desde.Value;
                inicio = Busqueda.PrimeroQueCumple(copia, l => l.FechaHora >= desde);
            }
            if (filtro.Hasta != null)
            {
                DateTime hasta = filtro.Hasta.Value;
                fin = Busqueda.PrimeroQueCumple(copia, l => l.FechaHora > hasta);
            }
            if (fin < inicio)
            {
                fin = inicio;
            }

            long? sensor = filtro.SensorId;
            Lectura[] resultado = Busqueda.Filtrar(copia, inicio, fin, l => sensor == null || l.SensorId == sensor);

            Comparison<Lectura> criterio = Comparador(filtro.Criterio);
            Comparison<Lectura> ordenar = criterio;
            if (filtro.Descendente)
            {
                ordenar = (a, b) => criterio(b, a);
            }

            if (Ordenamiento.EstaOrdenado(resultado, ordenar))
            {
            }
            else if (filtro.Criterio == CriterioOrden.Fecha && Ordenamiento.EstaOrdenado(resultado, criterio))
            {
                Ordenamiento.Invertir(resultado);
            }
            else
            {
                Ordenamiento.MergeSort(resultado, ordenar);
            }

            return new ResultadoConsulta
            {
                Lecturas = resultado,
                Milisegundos = total.Elapsed.TotalMilliseconds
            };
        }

        public static ResultadoConsulta BuscarPorId(Lectura[] copia, long id)
        {
            Stopwatch total = Stopwatch.StartNew();

            Lectura[] porId = copia;
            if (!Ordenamiento.EstaOrdenado(copia, PorId))
            {
                porId = (Lectura[])copia.Clone();
                Ordenamiento.MergeSort(porId, PorId);
            }

            int posicion = Busqueda.Binaria(porId, l => l.Id.CompareTo(id), out _);

            return new ResultadoConsulta
            {
                Lecturas = posicion >= 0 ? new[] { porId[posicion] } : Array.Empty<Lectura>(),
                Milisegundos = total.Elapsed.TotalMilliseconds
            };
        }
    }
}
