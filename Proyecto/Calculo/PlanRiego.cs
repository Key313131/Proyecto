using Proyecto.Algorithms;
using Proyecto.Domain;
using Proyecto.DynamicStructure;

namespace Proyecto.Calculo
{
    internal class ParametrosRiego
    {
        public double Temperatura { get; init; } = 22;
        public double HorasSol { get; init; } = 12;
        public double Presupuesto { get; init; }
        public double Tarifa { get; init; } = 5000;
        public TimeSpan Inicio { get; init; } = TimeSpan.FromHours(5);
        public double HorasDisponibles { get; init; } = 3;
    }

    internal class EntradaZona
    {
        public ZonaVerde Zona { get; init; } = null!;
        public double Humedad { get; init; }
        public bool Lloviendo { get; init; }
        public bool SinLecturas { get; init; }
    }

    internal class FilaPlan
    {
        public ZonaVerde Zona { get; init; } = null!;
        public double Humedad { get; init; }
        public bool Regar { get; set; }
        public string Motivo { get; set; } = "";
        public double Necesidad { get; init; }
        public double Minimo { get; init; }
        public double Litros { get; set; }
        public bool EnMinimo { get; set; }
        public TimeSpan? Desde { get; set; }
        public TimeSpan? Hasta { get; set; }
        public double Costo { get; set; }
        public double PorcentajeCubierto => Necesidad <= 0 ? 100 : Litros / Necesidad * 100;
    }

    internal class PlanRiego
    {
        public Lista<FilaPlan> Zonas { get; } = new Lista<FilaPlan>();
        public double CaudalPrincipal { get; set; }
        public double AguaDisponible { get; set; }
        public double LitrosPorDinero { get; set; }
        public double Limite { get; set; }
        public bool LimitaElDinero { get; set; }
        public bool Factible { get; set; } = true;
        public double TotalNecesidad { get; set; }
        public double TotalMinimo { get; set; }
        public double TotalLitros { get; set; }
        public double CostoTotal { get; set; }
        public Lista<string> Resumen { get; } = new Lista<string>();
    }

    internal static class PlanificadorRiego
    {
        public const double RadioTuboPrincipal = 0.0254;
        public const double VelocidadCentro = 1.2;

        public static double CaudalPrincipal()
        {
            double metrosCubicosPorSegundo = Integrales.FlujoTubo(RadioTuboPrincipal, VelocidadCentro);
            return metrosCubicosPorSegundo * 1000 * 60;
        }

        public static PlanRiego Calcular(IEnumerable<EntradaZona> entradas, ParametrosRiego p)
        {
            PlanRiego plan = new PlanRiego();
            Lista<ZonaReparto> aRegar = new Lista<ZonaReparto>();

            foreach (EntradaZona e in entradas)
            {
                VariablesAgua v = new VariablesAgua(p.Temperatura, e.Humedad, e.Zona.AreaM2, p.HorasSol);
                double objetivo = ModeloAgua.HumedadObjetivo(e.Zona);
                double necesidad = ModeloAgua.Necesidad(e.Zona, v);
                double minimo = ModeloAgua.Necesidad(e.Zona, v, e.Zona.HumedadMinima);

                FilaPlan fila = new FilaPlan { Zona = e.Zona, Humedad = e.Humedad, Necesidad = necesidad, Minimo = minimo };
                if (e.Lloviendo)
                {
                    fila.Motivo = "No: está lloviendo";
                }
                else if (e.Humedad >= objetivo)
                {
                    fila.Motivo = $"No: humedad suficiente ({e.Humedad:0.#} %)";
                }
                else
                {
                    fila.Regar = true;
                    fila.Motivo = e.Humedad < e.Zona.HumedadMinima
                        ? $"Sí: muy seco ({e.Humedad:0.#} % < {e.Zona.HumedadMinima:0.#} %)"
                        : $"Sí: bajo el objetivo ({e.Humedad:0.#} % < {objetivo:0.#} %)";
                    if (e.SinLecturas)
                    {
                        fila.Motivo += ", sin lecturas";
                    }
                    aRegar.Add(new ZonaReparto(e.Zona, e.Humedad, necesidad, minimo));
                    plan.TotalNecesidad += necesidad;
                    plan.TotalMinimo += minimo;
                }
                plan.Zonas.Add(fila);
            }

            plan.CaudalPrincipal = CaudalPrincipal();
            plan.AguaDisponible = plan.CaudalPrincipal * p.HorasDisponibles * 60;

            plan.LitrosPorDinero = p.Tarifa <= 0 ? 0 : p.Presupuesto / p.Tarifa * 1000;

            plan.LimitaElDinero = plan.LitrosPorDinero < plan.AguaDisponible;
            plan.Limite = Math.Min(plan.AguaDisponible, plan.LitrosPorDinero);

            ResultadoReparto reparto = RepartoLagrange.Repartir(aRegar, plan.Limite);
            plan.Factible = reparto.Factible;
            foreach (ZonaReparto z in reparto.Zonas)
            {
                FilaPlan fila = plan.Zonas.FirstOrDefault(f => f.Zona.Id == z.Zona.Id)!;
                fila.Litros = z.Asignado;
                fila.EnMinimo = z.EnMinimo && reparto.Factible;
                fila.Costo = z.Asignado / 1000 * p.Tarifa;
                plan.TotalLitros += z.Asignado;
                plan.CostoTotal += fila.Costo;
            }

            FilaPlan[] orden = plan.Zonas.Where(f => f.Regar && f.Litros > 0).ToArray();
            Ordenamiento.MergeSort(orden, (a, b) =>
                (a.Humedad - a.Zona.HumedadMinima).CompareTo(b.Humedad - b.Zona.HumedadMinima));
            TimeSpan reloj = p.Inicio;
            foreach (FilaPlan fila in orden)
            {
                TimeSpan duracion = TimeSpan.FromMinutes(fila.Litros / plan.CaudalPrincipal);
                fila.Desde = reloj;
                fila.Hasta = reloj + duracion;
                reloj += duracion;
            }

            EscribirResumen(plan, p, orden);
            return plan;
        }

        private static void EscribirResumen(PlanRiego plan, ParametrosRiego p, FilaPlan[] orden)
        {
            int total = plan.Zonas.Count;
            int necesitan = plan.Zonas.Count(f => f.Regar);
            if (necesitan == 0)
            {
                plan.Resumen.Add(total == 0 ? "No hay zonas activas." : "Hoy no hace falta regar ninguna zona.");
                return;
            }

            if (orden.Length > 0)
            {
                TimeSpan fin = orden[^1].Hasta!.Value;
                plan.Resumen.Add($"Hoy se riegan {orden.Length} de {total} zonas: {plan.TotalLitros:N0} L por {plan.CostoTotal:N0} $, "
                    + $"de {Hora(p.Inicio)} a {Hora(fin)}.");
            }
            else
            {
                plan.Resumen.Add($"{necesitan} zona(s) necesitan agua, pero hoy no hay agua ni presupuesto para regar.");
            }

            if (!plan.Factible)
            {
                double falta = plan.TotalMinimo - plan.Limite;
                plan.Resumen.Add($"ATENCIÓN: no alcanza para mantener la humedad mínima. Faltan {falta:N0} L "
                    + (plan.LimitaElDinero ? $"({falta / 1000 * p.Tarifa:N0} $ más de presupuesto)." : "(más horas de riego)."));
            }
            else if (plan.TotalLitros < plan.TotalNecesidad - 0.5)
            {
                string causa = plan.LimitaElDinero ? "el presupuesto" : $"el agua disponible en {p.HorasDisponibles:0.#} h";
                plan.Resumen.Add($"No alcanza para todo: se cubre el {plan.TotalLitros / plan.TotalNecesidad * 100:0} % "
                    + $"(lo limita {causa}). Se repartió protegiendo la humedad mínima de cada zona.");
            }
            else
            {
                double sobra = plan.Limite - plan.TotalLitros;
                plan.Resumen.Add(plan.LimitaElDinero
                    ? $"Alcanza para todo. Sobran {sobra / 1000 * p.Tarifa:N0} $ del presupuesto."
                    : $"Alcanza para todo. Quedan {sobra / plan.CaudalPrincipal:N0} min libres en la ventana de riego.");
            }
        }

        public static string Hora(TimeSpan t)
        {
            TimeSpan delDia = TimeSpan.FromMinutes(Math.Round(t.TotalMinutes) % (24 * 60));
            return $"{(int)delDia.TotalHours:00}:{delDia.Minutes:00}";
        }
    }
}
