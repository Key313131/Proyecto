using Proyecto.Domain;

namespace Proyecto.Calculo
{
    internal readonly record struct VariablesAgua(double Temperatura, double Humedad, double Area, double HorasSol);

    internal static class ModeloAgua
    {
        public const double Porosidad = 0.4;
        public const double MargenObjetivo = 15;
        public const double HorasLuzAnuales = 4380;

        public static double HumedadObjetivo(ZonaVerde zona)
        {
            return Math.Min(100, zona.HumedadMinima + MargenObjetivo);
        }

        public static double Et0(double temperatura, double horasSol)
        {
            double p = horasSol / HorasLuzAnuales * 100;
            return Math.Max(0, p * (0.46 * temperatura + 8.13));
        }

        public static double LaminaReposicion(double humedad, double humedadObjetivo, double raiz)
        {
            return Math.Max(0, humedadObjetivo - humedad) / 100 * raiz * 1000 * Porosidad;
        }

        public static double Necesidad(ZonaVerde zona, VariablesAgua v)
        {
            return Necesidad(zona, v, HumedadObjetivo(zona));
        }

        public static double Necesidad(ZonaVerde zona, VariablesAgua v, double humedadObjetivo)
        {
            double evaporacion = zona.Kc * Et0(v.Temperatura, v.HorasSol);
            double reposicion = LaminaReposicion(v.Humedad, humedadObjetivo, zona.ProfundidadRaizM);
            return v.Area * (evaporacion + reposicion);
        }
    }
}
