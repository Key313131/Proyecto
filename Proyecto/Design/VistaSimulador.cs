using Proyecto.Domain;
using Proyecto.Servicios;
using Proyecto.Presentacion;
using Proyecto.Simulation;

namespace Proyecto.Design
{
    public partial class VistaSimulador : UserControl
    {
        private readonly SimuladorSensores _sim;
        private readonly ServicioSensores _sensores;
        private readonly ServicioZonas _zonas;

        public VistaSimulador()
        {
            InitializeComponent();
            _sim = SimuladorSensores.GetInstance();
            _sensores = new ServicioSensores();
            _zonas = new ServicioZonas();

            _sim.Retomar();

            Tema.Tabla(dgvLecturas);
            dgvLecturas.Columns.Add(Tema.Columna("Sensor", "Sensor", 70));
            dgvLecturas.Columns.Add(Tema.Columna("Zona", "Zona", 0));
            dgvLecturas.Columns.Add(Tema.Columna("Tipo", "Tipo", 130));
            dgvLecturas.Columns.Add(Tema.Columna("Valor", "Valor", 120));
            dgvLecturas.Columns.Add(Tema.Columna("Hora", "Hora simulada", 150));

            nudIntervalo.Value = Math.Clamp(_sim.IntervaloMs, (int)nudIntervalo.Minimum, (int)nudIntervalo.Maximum);

            _sim.PasoTerminado += Refrescar;
            _sim.Aviso += AgregarEvento;

            Disposed += (s, a) =>
            {
                _sim.PasoTerminado -= Refrescar;
                _sim.Aviso -= AgregarEvento;
            };

            foreach (string aviso in _sim.Historial)
            {
                lstEventos.Items.Insert(0, aviso);
            }

            Refrescar();
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            if (!_sensores.HaySimulables())
            {
                UiHelper.Aviso("No hay sensores activos en zonas activas para simular.");
                return;
            }

            _sim.IntervaloMs = (int)nudIntervalo.Value;
            _sim.Iniciar();
            Refrescar();
        }

        private void btnDetener_Click(object sender, EventArgs e)
        {
            _sim.Detener();
            Refrescar();
        }

        private void nudIntervalo_ValueChanged(object sender, EventArgs e)
        {
            _sim.IntervaloMs = (int)nudIntervalo.Value;
        }

        private void Refrescar()
        {

            int cantidad = _sim.UltimasLecturas.Count();
            if (dgvLecturas.Rows.Count != cantidad)
            {
                dgvLecturas.Rows.Clear();
                for (int i = 0; i < cantidad; i++)
                {
                    dgvLecturas.Rows.Add();
                }
            }

            int fila = 0;
            foreach (Lectura l in _sim.UltimasLecturas)
            {
                Sensor? sensor = _sensores.Buscar(l.SensorId);
                ZonaVerde? zona = sensor == null ? null : _zonas.Buscar(sensor.ZonaId);
                string regando = zona != null && _sim.RegandoZona(zona.Id) ? " (regando)" : "";

                dgvLecturas.Rows[fila].SetValues(
                    l.SensorId,
                    zona == null ? "?" : $"{zona.Id} - {zona.Nombre}{regando}",
                    sensor?.Tipo.ToString() ?? "?",
                    $"{l.Valor:0.##} {sensor?.Unidad}",
                    l.FechaHora.ToString("dd/MM HH:mm"));
                fila++;
            }

            lblReloj.Text = $"Hora simulada\n{_sim.Reloj:dd/MM/yyyy HH:mm}";
            lblClima.Text = _sim.Lloviendo ? "Lloviendo" : "Sin lluvia";
            lblTotal.Text = $"Generadas: {_sim.TotalGeneradas}";
            lblCola.Text = $"En cola: {_sim.EnCola}";
            lblEstado.Text = _sim.EnMarcha
                ? $"En marcha: cada {_sim.IntervaloMs} ms avanza {SimuladorSensores.PasoSimulado.TotalMinutes} min"
                : "Detenido";

            btnIniciar.Enabled = !_sim.EnMarcha;
            btnDetener.Enabled = _sim.EnMarcha;

            btnIniciar.BackColor = btnIniciar.Enabled ? Color.LimeGreen : Tema.Linea;
            btnDetener.BackColor = btnDetener.Enabled ? Color.FromArgb(214, 69, 69) : Tema.Linea;
        }

        private void AgregarEvento(string texto)
        {
            lstEventos.Items.Insert(0, texto);
            if (lstEventos.Items.Count > SimuladorSensores.MaxHistorial)
            {
                lstEventos.Items.RemoveAt(lstEventos.Items.Count - 1);
            }
        }
    }
}
