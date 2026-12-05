using Proyecto.Domain;
using Proyecto.DynamicStructure;

namespace Proyecto.Calculo
{
    internal class ZonaReparto
    {
        public ZonaVerde Zona { get; }
        public double Humedad { get; }
        public double Necesidad { get; }
        public double Minimo { get; }
        public double Asignado { get; set; }
        public bool EnMinimo { get; set; }

        public double Peso => Zona.Kc / Zona.AreaM2;
        public double PorcentajeCubierto => Necesidad <= 0 ? 100 : Asignado / Necesidad * 100;

        public ZonaReparto(ZonaVerde zona, double humedad, double necesidad, double minimo)
        {
            Zona = zona;
            Humedad = humedad;
            Necesidad = necesidad;
            Minimo = minimo;
        }
    }

    internal class ResultadoReparto
    {
        public Lista<ZonaReparto> Zonas { get; } = new Lista<ZonaReparto>();
        public double Litros { get; set; }
        public double Lambda { get; set; }
        public bool Factible { get; set; } = true;
        public double TotalNecesidad { get; set; }
        public double TotalMinimo { get; set; }
        public double TotalAsignado { get; set; }
    }

    internal static class RepartoLagrange
    {
        public static ResultadoReparto Repartir(Lista<ZonaReparto> zonas, double litros)
        {
            ResultadoReparto r = new ResultadoReparto();
            r.Litros = litros;
            foreach (ZonaReparto z in zonas)
            {
                r.Zonas.Add(z);
                r.TotalNecesidad += z.Necesidad;
                r.TotalMinimo += z.Minimo;
            }

            if (r.Zonas.Count == 0)
            {
                return r;
            }

            if (litros >= r.TotalNecesidad)
            {
                foreach (ZonaReparto z in r.Zonas)
                {
                    z.Asignado = z.Necesidad;
                }
                r.TotalAsignado = r.TotalNecesidad;
                return r;
            }

            if (litros < r.TotalMinimo)
            {
                r.Factible = false;
                foreach (ZonaReparto z in r.Zonas)
                {
                    z.Asignado = r.TotalMinimo <= 0 ? 0 : litros * z.Minimo / r.TotalMinimo;
                    z.EnMinimo = true;
                }
                r.TotalAsignado = litros;
                return r;
            }

            bool huboCambios = true;
            while (huboCambios)
            {
                double litrosLibres = litros;
                double sumaW = 0;
                double sumaInversos = 0;

                foreach (ZonaReparto z in r.Zonas)
                {
                    if (z.EnMinimo)
                    {
                        litrosLibres -= z.Minimo;
                    }
                    else
                    {
                        sumaW += z.Necesidad;
                        sumaInversos += 1 / z.Peso;
                    }
                }

                r.Lambda = 2 * (sumaW - litrosLibres) / sumaInversos;

                huboCambios = false;
                foreach (ZonaReparto z in r.Zonas)
                {
                    if (z.EnMinimo)
                    {
                        z.Asignado = z.Minimo;
                        continue;
                    }

                    z.Asignado = z.Necesidad - r.Lambda / (2 * z.Peso);
                    if (z.Asignado < z.Minimo)
                    {
                        z.EnMinimo = true;
                        huboCambios = true;
                    }
                }
            }

            foreach (ZonaReparto z in r.Zonas)
            {
                r.TotalAsignado += z.Asignado;
            }

            return r;
        }
    }
}
