namespace Proyecto.Calculo
{
    internal static class Integrales
    {
        public static double Doble(Func<double, double, double> f, double a, double b, double c, double d, int n = 40)
        {
            n = Par(n);
            double hx = (b - a) / n;
            double hy = (d - c) / n;
            double suma = 0;

            for (int i = 0; i <= n; i++)
            {
                double x = a + i * hx;
                for (int j = 0; j <= n; j++)
                {
                    double y = c + j * hy;
                    suma += Peso(i, n) * Peso(j, n) * f(x, y);
                }
            }
            return suma * hx * hy / 9;
        }

        public static double FlujoTubo(double radio, double vmax, int n = 60)
        {
            return Doble((r, theta) => vmax * (1 - r * r / (radio * radio)) * r,
                0, radio, 0, 2 * Math.PI, n);
        }

        private static double Peso(int i, int n)
        {
            if (i == 0 || i == n)
            {
                return 1;
            }
            return i % 2 == 1 ? 4 : 2;
        }

        private static int Par(int n)
        {
            n = Math.Max(2, n);
            return n % 2 == 0 ? n : n + 1;
        }
    }
}
