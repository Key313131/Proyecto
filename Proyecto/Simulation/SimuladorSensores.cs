using Proyecto.Calculo;
using Proyecto.Domain;
using Proyecto.DynamicStructure;
using Proyecto.Exceptions;
using Proyecto.Infraestructure;

namespace Proyecto.Simulation
{
    internal class SimuladorSensores
    {
        #region Singleton
        private static SimuladorSensores? instance;

        public static SimuladorSensores GetInstance()
        {
            if (instance == null)
            {
                instance = new SimuladorSensores();
            }
            return instance;
        }
        #endregion

        public static readonly TimeSpan PasoSimulado = TimeSpan.FromMinutes(10);
        public const int PasosPorGuardado = 5;

        public const double HorasLuz = 12;

        public const double ProbabilidadLluvia = 0.003;

        private readonly Random _azar = new Random();
        private readonly Cola<Lectura> _pendientes = new Cola<Lectura>();
        private readonly Lista<EstadoZona> _estados = new Lista<EstadoZona>();
        private Lista<Lectura> _ultimas = new Lista<Lectura>();

        public const int MaxHistorial = 200;
        private readonly Cola<string> _historial = new Cola<string>();

        private CancellationTokenSource? _cancelar;
        private long _siguienteId;
        private bool _retomado;
        private int _pasosSinGuardar;

        private int _pasosDeLluviaRestantes;
        private double _intensidadLluvia;

        public int IntervaloMs { get; set; } = 1000;
        public DateTime Reloj { get; private set; } = DateTime.Now;
        public bool EnMarcha => _cancelar != null;
        public bool Lloviendo => _pasosDeLluviaRestantes > 0;
        public long TotalGeneradas { get; private set; }
        public int EnCola => _pendientes.Count;
        public IEnumerable<Lectura> UltimasLecturas => _ultimas;
        public IEnumerable<string> Historial => _historial;

        public event Action? PasoTerminado;
        public event Action<string>? Aviso;

        private SimuladorSensores() { }

        public void Iniciar()
        {
            if (EnMarcha)
            {
                return;
            }

            Retomar();
            _cancelar = new CancellationTokenSource();

            _ = BucleAsync(_cancelar.Token);
            Avisar($"{Reloj:HH:mm} Simulación iniciada");
        }

        public void Detener()
        {
            if (_cancelar == null)
            {
                return;
            }

            _cancelar.Cancel();
            _cancelar.Dispose();
            _cancelar = null;

            Guardar();
            Avisar($"{Reloj:HH:mm} Simulación detenida, lecturas guardadas");
        }

        private async Task BucleAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(IntervaloMs, token);

                    Paso();

                    _pasosSinGuardar++;
                    if (_pasosSinGuardar >= PasosPorGuardado)
                    {
                        Guardar();
                    }

                    PasoTerminado?.Invoke();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Detener();
                Avisar($"La simulación se detuvo por un error: {ex.Message}");
                PasoTerminado?.Invoke();
            }
        }

        public void Retomar()
        {
            if (_retomado)
            {
                return;
            }

            RepositoryLectura repo = RepositoryLectura.GetInstance();
            _siguienteId = repo.SiguienteId();

            DateTime? ultima = repo.UltimaFecha();
            if (ultima != null)
            {
                Reloj = ultima.Value;
            }
            _retomado = true;
        }

        public void Paso()
        {
            Retomar();

            Reloj += PasoSimulado;
            double temperatura = Temperatura(Reloj);
            double lluvia = Llover();

            Lista<Lectura> nuevas = new Lista<Lectura>();
            RepositorySensor sensores = RepositorySensor.GetInstance();

            foreach (ZonaVerde zona in RepositoryZona.GetInstance().GetAll())
            {
                if (!zona.Activo)
                {
                    continue;
                }

                EstadoZona estado = EstadoDe(zona);
                ActualizarHumedad(zona, estado, temperatura, lluvia);

                foreach (Sensor sensor in sensores.GetByZona(zona.Id))
                {
                    if (!sensor.Activo)
                    {
                        continue;
                    }

                    double valor = Math.Round(Medir(sensor, zona, estado, temperatura, lluvia), 2);
                    Lectura lectura = Lectura.Create(_siguienteId++, sensor.Id, Reloj, valor);

                    _pendientes.Enqueue(lectura);
                    nuevas.Add(lectura);
                    TotalGeneradas++;
                }
            }

            _ultimas = nuevas;
        }

        public void Guardar()
        {
            _pasosSinGuardar = 0;
            RepositoryLectura repo = RepositoryLectura.GetInstance();

            while (!_pendientes.IsEmpty)
            {
                Lectura lectura = _pendientes.Dequeue()!;
                try
                {
                    repo.Add(lectura);
                }
                catch (DomainExceptions ex)
                {
                    Avisar($"Lectura {lectura.Id} descartada: {ex.Message}");
                }
            }

            try
            {
                repo.Commit();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Avisar($"No se pudo escribir lecturas.csv: {ex.Message}");
            }
        }

        private void Avisar(string texto)
        {
            _historial.Enqueue(texto);
            if (_historial.Count > MaxHistorial)
            {
                _historial.Dequeue();
            }
            Aviso?.Invoke(texto);
        }

        public double? HumedadDe(long zonaId)
        {
            return _estados.FirstOrDefault(e => e.ZonaId == zonaId)?.Humedad;
        }

        public bool RegandoZona(long zonaId)
        {
            return _estados.FirstOrDefault(e => e.ZonaId == zonaId)?.Regando ?? false;
        }

        private double Temperatura(DateTime hora)
        {
            double h = hora.Hour + hora.Minute / 60.0;
            return 22 + 8 * Math.Sin(2 * Math.PI * (h - 9) / 24);
        }

        private double Llover()
        {
            if (_pasosDeLluviaRestantes == 0 && _azar.NextDouble() < ProbabilidadLluvia)
            {
                _pasosDeLluviaRestantes = _azar.Next(3, 13);
                _intensidadLluvia = 0.2 + _azar.NextDouble() * 1.8;
                Avisar($"{Reloj:HH:mm} Empezó a llover");
            }

            if (_pasosDeLluviaRestantes == 0)
            {
                return 0;
            }

            _pasosDeLluviaRestantes--;
            if (_pasosDeLluviaRestantes == 0)
            {
                Avisar($"{Reloj:HH:mm} Dejó de llover");
            }
            return _intensidadLluvia;
        }

        private EstadoZona EstadoDe(ZonaVerde zona)
        {
            EstadoZona? estado = _estados.FirstOrDefault(e => e.ZonaId == zona.Id);
            if (estado == null)
            {
                double inicial = Math.Min(100, zona.HumedadMinima + 3 + _azar.NextDouble() * 10);
                estado = new EstadoZona(zona.Id, inicial);
                _estados.Add(estado);
            }
            return estado;
        }

        private void ActualizarHumedad(ZonaVerde zona, EstadoZona estado, double temperatura, double lluvia)
        {
            double mmPorPorcentaje = zona.ProfundidadRaizM * 1000 * ModeloAgua.Porosidad / 100;
            double pasosPorDia = TimeSpan.FromDays(1) / PasoSimulado;

            double perdida = zona.Kc * ModeloAgua.Et0(temperatura, HorasLuz) / pasosPorDia;
            double riego = estado.Regando ? CaudalRiego(zona) * PasoSimulado.TotalMinutes / zona.AreaM2 : 0;
            estado.Humedad = Math.Clamp(estado.Humedad + (lluvia + riego - perdida) / mmPorPorcentaje, 0, 100);

            if (!estado.Regando && estado.Humedad < zona.HumedadMinima && lluvia == 0)
            {
                estado.Regando = true;
                Avisar($"{Reloj:HH:mm} {zona.Nombre}: humedad {estado.Humedad:0.#} % < {zona.HumedadMinima} %, inicia riego");
            }
            else if (estado.Regando && estado.Humedad >= ModeloAgua.HumedadObjetivo(zona))
            {
                estado.Regando = false;
                Avisar($"{Reloj:HH:mm} {zona.Nombre}: termina riego");
            }
        }

        private double Medir(Sensor sensor, ZonaVerde zona, EstadoZona estado, double temperatura, double lluvia)
        {
            return sensor.Tipo switch
            {
                TipoSensor.HumedadSuelo => Math.Clamp(estado.Humedad + Ruido(1.0), 0, 100),
                TipoSensor.Temperatura => temperatura + Ruido(0.3),
                TipoSensor.Lluvia => lluvia,
                TipoSensor.Caudal => estado.Regando ? CaudalRiego(zona) * (1 + Ruido(0.02)) : 0,
                _ => 0
            };
        }

        public static double CaudalRiego(ZonaVerde zona)
        {
            return Math.Max(2, zona.AreaM2 * 0.05);
        }

        private double Ruido(double maximo)
        {
            return (_azar.NextDouble() * 2 - 1) * maximo;
        }
    }
}
