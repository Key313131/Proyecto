using Proyecto.Domain;

namespace Proyecto.Calculo
{
    internal readonly record struct ResultadoConsumo(double Litros, int Tramos, int Huecos);

    internal static class Consumo
    {
        public static ResultadoConsumo Litros(Lectura[] ordenadas, TimeSpan huecoMaximo)
        {
            double litros = 0;
            int tramos = 0;
            int huecos = 0;

            for (int i = 1; i < ordenadas.Length; i++)
            {
                Lectura antes = ordenadas[i - 1];
                Lectura despues = ordenadas[i];
                TimeSpan dt = despues.FechaHora - antes.FechaHora;

                if (dt <= TimeSpan.Zero)
                {
                    continue;
                }
                if (dt > huecoMaximo)
                {
                    huecos++;
                    continue;
                }

                litros += (antes.Valor + despues.Valor) / 2 * dt.TotalMinutes;
                tramos++;
            }
            return new ResultadoConsumo(litros, tramos, huecos);
        }
    }
}
