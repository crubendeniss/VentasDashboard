using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace VentasDashboard
{
    // Dashboard de resultados del sistema de ventas (pantalla armada por codigo)
    public class FrmDashboard : Form
    {
        private DashboardDatos datos = new DashboardDatos();
        private Label lblActualizado;
        private Label[] kpiValor = new Label[8];
        private Chart chVentasDia;
        private Chart chPago;
        private Chart chDistrito;
        private Chart chTop;
        private Chart chInventario;
        private DataGridView dgvAlertas;

        private static readonly Color[] PALETA = new Color[]
        {
            Color.SteelBlue, Color.SeaGreen, Color.Orange, Color.IndianRed,
            Color.MediumPurple, Color.Teal, Color.Goldenrod, Color.SlateGray
        };

        public FrmDashboard()
        {
            this.Text = "Dashboard de ventas";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(1320, 820);
            this.MinimumSize = new Size(1100, 700);
            this.BackColor = Color.FromArgb(238, 241, 245);
            this.Font = new Font("Segoe UI", 9F);

            Construir();
            this.Load += FrmDashboard_Load;
        }

        // ---------- Armado de la pantalla ----------

        private void Construir()
        {
            TableLayoutPanel raiz = new TableLayoutPanel();
            raiz.Dock = DockStyle.Fill;
            raiz.ColumnCount = 1;
            raiz.RowCount = 4;
            raiz.Padding = new Padding(12);
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            raiz.Controls.Add(CrearEncabezado(), 0, 0);
            raiz.Controls.Add(CrearTarjetas(), 0, 1);
            raiz.Controls.Add(CrearFilaGraficos(), 0, 2);
            raiz.Controls.Add(CrearFilaInferior(), 0, 3);

            this.Controls.Add(raiz);
        }

        private Control CrearEncabezado()
        {
            TableLayoutPanel h = new TableLayoutPanel();
            h.Dock = DockStyle.Fill;
            h.ColumnCount = 6;
            h.RowCount = 2;
            h.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            h.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            h.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int columna = 1; columna < h.ColumnCount - 1; columna++)
                h.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            h.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));

            Label titulo = new Label();
            titulo.Text = "DASHBOARD DE VENTAS";
            titulo.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titulo.ForeColor = Color.FromArgb(30, 41, 70);
            titulo.Dock = DockStyle.Fill;
            titulo.TextAlign = ContentAlignment.MiddleLeft;

            lblActualizado = new Label();
            lblActualizado.Text = "";
            lblActualizado.ForeColor = Color.FromArgb(90, 100, 120);
            lblActualizado.AutoSize = true;
            lblActualizado.Dock = DockStyle.Fill;
            lblActualizado.TextAlign = ContentAlignment.MiddleLeft;

            Button actualizar = new Button();
            actualizar.Text = "Actualizar";
            actualizar.Dock = DockStyle.Fill;
            actualizar.Margin = new Padding(10, 8, 0, 8);
            actualizar.Click += btnActualizar_Click;

            h.Controls.Add(titulo, 0, 0);
            h.Controls.Add(lblActualizado, 0, 1);
            h.Controls.Add(actualizar, 1, 0);
            h.SetRowSpan(actualizar, 2);

            var nuevaVenta = new Button
            {
                Text = "Nueva venta",
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 8, 0, 8)
            };
            nuevaVenta.Click += btnNuevaVenta_Click;
            h.Controls.Add(nuevaVenta, 2, 0);
            h.SetRowSpan(nuevaVenta, 2);

            var nuevoCliente = new Button
            {
                Text = "Nuevo cliente",
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 8, 0, 8)
            };
            nuevoCliente.Click += btnNuevoCliente_Click;
            h.Controls.Add(nuevoCliente, 3, 0);
            h.SetRowSpan(nuevoCliente, 2);

            var exportar = new Button { Text = "Exportar Excel", Dock = DockStyle.Fill, Margin = new Padding(8, 8, 0, 8) };
            exportar.Click += ExportarExcel;
            h.Controls.Add(exportar, 4, 0);
            h.SetRowSpan(exportar, 2);

            var opciones = new Button { Text = "Opciones ▾", Dock = DockStyle.Fill, Margin = new Padding(8, 8, 0, 8) };
            var menuOpciones = new ContextMenuStrip();
            var respaldar = new ToolStripMenuItem("Respaldar BD (.bak)");
            respaldar.Click += async (sender, args) => await RespaldarBase(opciones);
            menuOpciones.Items.Add(respaldar);
            opciones.Click += (sender, args) => menuOpciones.Show(
                opciones, new Point(opciones.Width, opciones.Height), ToolStripDropDownDirection.BelowLeft);
            opciones.Disposed += (sender, args) => menuOpciones.Dispose();
            h.Controls.Add(opciones, 5, 0);
            h.SetRowSpan(opciones, 2);

            return h;
        }

        private Panel Tarjeta(string caption, Color color, out Label valor)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Color.White;
            p.Margin = new Padding(5, 4, 5, 4);

            valor = new Label();
            valor.Dock = DockStyle.Fill;
            valor.Text = "-";
            valor.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            valor.ForeColor = color;
            valor.TextAlign = ContentAlignment.MiddleLeft;
            valor.Padding = new Padding(10, 0, 0, 0);

            Label cap = new Label();
            cap.Dock = DockStyle.Bottom;
            cap.Height = 34;
            cap.Text = caption;
            cap.Font = new Font("Segoe UI", 8.5F);
            cap.ForeColor = Color.FromArgb(90, 100, 120);
            cap.Padding = new Padding(10, 0, 4, 4);

            Panel franja = new Panel();
            franja.Dock = DockStyle.Left;
            franja.Width = 6;
            franja.BackColor = color;

            p.Controls.Add(valor);
            p.Controls.Add(cap);
            p.Controls.Add(franja);
            return p;
        }

        private Control CrearTarjetas()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 8;
            t.RowCount = 1;
            for (int i = 0; i < 8; i++)
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12.5F));

            string[] captions = new string[]
            {
                "Ventas realizadas", "Monto vendido", "Ticket promedio", "Productos",
                "Unidades en stock", "Unidades por vencer (remate)", "Unidades vencidas", "Unidades contaminadas"
            };
            Color[] colores = new Color[]
            {
                Color.SteelBlue, Color.SeaGreen, Color.Teal, Color.SlateGray,
                Color.MediumPurple, Color.DarkOrange, Color.IndianRed, Color.Purple
            };

            for (int i = 0; i < 8; i++)
            {
                Label v;
                Panel tarjeta = Tarjeta(captions[i], colores[i], out v);
                kpiValor[i] = v;
                t.Controls.Add(tarjeta, i, 0);
            }
            return t;
        }

        private Chart NuevoChart()
        {
            Chart ch = new Chart();
            ch.Dock = DockStyle.Fill;
            ch.BackColor = Color.White;
            ch.Margin = new Padding(5);

            ChartArea area = new ChartArea("area");
            area.BackColor = Color.White;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = Color.Gainsboro;
            area.AxisX.Interval = 1;
            area.AxisX.LabelStyle.Font = new Font("Segoe UI", 8F);
            area.AxisY.LabelStyle.Font = new Font("Segoe UI", 8F);
            ch.ChartAreas.Add(area);

            Legend leyenda = new Legend("leyenda");
            leyenda.Docking = Docking.Bottom;
            leyenda.Font = new Font("Segoe UI", 8.5F);
            ch.Legends.Add(leyenda);
            return ch;
        }

        private Control CrearFilaGraficos()
        {
            TableLayoutPanel f = new TableLayoutPanel();
            f.Dock = DockStyle.Fill;
            f.ColumnCount = 3;
            f.RowCount = 1;
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));

            chVentasDia = NuevoChart();
            chPago = NuevoChart();
            chDistrito = NuevoChart();

            f.Controls.Add(chVentasDia, 0, 0);
            f.Controls.Add(chPago, 1, 0);
            f.Controls.Add(chDistrito, 2, 0);
            return f;
        }

        private Control CrearFilaInferior()
        {
            TableLayoutPanel f = new TableLayoutPanel();
            f.Dock = DockStyle.Fill;
            f.ColumnCount = 3;
            f.RowCount = 1;
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));

            chTop = NuevoChart();
            chInventario = NuevoChart();

            Panel pa = new Panel();
            pa.Dock = DockStyle.Fill;
            pa.BackColor = Color.White;
            pa.Margin = new Padding(5);

            Label t = new Label();
            t.Text = "Alertas de vencimiento y lotes con problemas";
            t.Dock = DockStyle.Top;
            t.Height = 34;
            t.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            t.ForeColor = Color.FromArgb(40, 50, 70);
            t.TextAlign = ContentAlignment.MiddleLeft;
            t.Padding = new Padding(8, 0, 0, 0);

            dgvAlertas = new DataGridView();
            dgvAlertas.Dock = DockStyle.Fill;
            dgvAlertas.BorderStyle = BorderStyle.None;
            dgvAlertas.BackgroundColor = Color.White;
            dgvAlertas.AllowUserToAddRows = false;
            dgvAlertas.AllowUserToDeleteRows = false;
            dgvAlertas.ReadOnly = true;
            dgvAlertas.RowHeadersVisible = false;
            dgvAlertas.MultiSelect = false;
            dgvAlertas.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvAlertas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvAlertas.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgvAlertas.CellFormatting += dgvAlertas_CellFormatting;

            pa.Controls.Add(dgvAlertas);
            pa.Controls.Add(t);

            f.Controls.Add(chTop, 0, 0);
            f.Controls.Add(chInventario, 1, 0);
            f.Controls.Add(pa, 2, 0);
            return f;
        }

        // ---------- Carga de datos ----------

        private void FrmDashboard_Load(object sender, EventArgs e)
        {
            Cargar();
        }

        private void btnActualizar_Click(object sender, EventArgs e)
        {
            Cargar();
        }

        private async void ExportarExcel(object sender, EventArgs e)
        {
            using (var dialogo = new SaveFileDialog
            {
                Filter = "Libro de Excel (*.xlsx)|*.xlsx",
                FileName = "SYNKAT-reporte-" + DateTime.Now.ToString("yyyyMMdd") + ".xlsx",
                DefaultExt = "xlsx",
                AddExtension = true
            })
            {
                if (dialogo.ShowDialog(this) != DialogResult.OK)
                    return;

                var boton = (Button)sender;
                string ruta = dialogo.FileName;
                boton.Enabled = false;
                try
                {
                    await Task.Run(() => ReporteExcel.Guardar(ruta, datos.Indicadores(), datos.Alertas()));
                    if (!IsDisposed)
                        MessageBox.Show(this, "Reporte guardado en:" + Environment.NewLine + ruta, "Exportar Excel");
                }
                catch (Exception ex) when (ex is SqlException || ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    if (!IsDisposed)
                        MessageBox.Show(this, ex.Message, "No se pudo exportar el reporte");
                }
                finally
                {
                    if (!IsDisposed)
                        boton.Enabled = true;
                }
            }
        }

        private async Task RespaldarBase(Button boton)
        {
            boton.Enabled = false;
            try
            {
                string ruta = await Task.Run(() => datos.RespaldarBase());
                if (!IsDisposed)
                    MessageBox.Show(this, "Respaldo guardado en el servidor SQL:" + Environment.NewLine + ruta, "Respaldar BD");
            }
            catch (SqlException ex)
            {
                if (!IsDisposed)
                    MessageBox.Show(this, ex.Message, "No se pudo respaldar BD_VENTAS");
            }
            finally
            {
                if (!IsDisposed)
                    boton.Enabled = true;
            }
        }

        private void btnNuevoCliente_Click(object sender, EventArgs e)
        {
            try
            {
                using (var formulario = new FrmNuevoCliente(datos))
                {
                    if (formulario.ShowDialog(this) == DialogResult.OK)
                        MessageBox.Show(this, "Cliente registrado.", "Nuevo cliente");
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudieron cargar los distritos");
            }
        }

        private void btnNuevaVenta_Click(object sender, EventArgs e)
        {
            try
            {
                using (var formulario = new FrmNuevaVenta(datos))
                {
                    if (formulario.ShowDialog(this) == DialogResult.OK)
                    {
                        Cargar();
                        MostrarComprobante(formulario.VentaId);
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudieron cargar los datos de venta");
            }
        }

        private void MostrarComprobante(int ventaId)
        {
            try
            {
                ComprobanteHtml.Abrir(datos.DatosComprobante(ventaId));
            }
            catch (Exception ex) when (ex is SqlException || ex is System.IO.IOException
                || ex is UnauthorizedAccessException || ex is InvalidOperationException
                || ex is System.ComponentModel.Win32Exception)
            {
                MessageBox.Show(this,
                    $"La venta n.º {ventaId} quedó registrada. No se pudo abrir el comprobante."
                    + Environment.NewLine + ex.Message, "Comprobante");
            }
        }

        private void Cargar()
        {
            try
            {
                DataRow k = datos.Indicadores();
                kpiValor[0].Text = Convert.ToInt32(k["ventas"]).ToString("N0");
                kpiValor[1].Text = "S/ " + Convert.ToDecimal(k["monto"]).ToString("N2");
                kpiValor[2].Text = "S/ " + Convert.ToDecimal(k["ticket"]).ToString("N2");
                kpiValor[3].Text = Convert.ToInt32(k["productos"]).ToString("N0");
                kpiValor[4].Text = Convert.ToInt32(k["unidades"]).ToString("N0");
                kpiValor[5].Text = Convert.ToInt32(k["remate"]).ToString("N0");
                kpiValor[6].Text = Convert.ToInt32(k["vencidas"]).ToString("N0");
                kpiValor[7].Text = Convert.ToInt32(k["contaminadas"]).ToString("N0");

                Dibujar(chVentasDia, "Ventas por día (S/)", datos.VentasPorDia(), SeriesChartType.Column, true, false);
                Dibujar(chPago, "Ventas por tipo de pago (S/)", datos.VentasPorTipoPago(), SeriesChartType.Pie, true, false);
                Dibujar(chDistrito, "Unidades vendidas por distrito", datos.ConsumoPorDistrito(), SeriesChartType.Column, false, false);
                Dibujar(chTop, "Top 5 productos más vendidos (unidades)", datos.TopProductos(), SeriesChartType.Bar, false, false);
                Dibujar(chInventario, "Inventario según estado del lote (unidades)", datos.EstadoInventario(), SeriesChartType.Doughnut, false, true);

                dgvAlertas.DataSource = datos.Alertas();
                dgvAlertas.Columns["CODIGO_LOTE"].HeaderText = "Lote";
                dgvAlertas.Columns["PRODUCTO"].HeaderText = "Producto";
                dgvAlertas.Columns["FECHA_VENCIMIENTO"].HeaderText = "Vence";
                dgvAlertas.Columns["FECHA_VENCIMIENTO"].DefaultCellStyle.Format = "dd/MM/yyyy";
                dgvAlertas.Columns["DIAS_PARA_VENCER"].HeaderText = "Días";
                dgvAlertas.Columns["STOCK_LOTE"].HeaderText = "Stock";
                dgvAlertas.Columns["ESTADO_ALERTA"].HeaderText = "Estado";
                dgvAlertas.Columns["ACCION"].HeaderText = "Acción";
                dgvAlertas.Columns["PRODUCTO"].FillWeight = 220;
                dgvAlertas.Columns["PRODUCTO"].MinimumWidth = 130;
                dgvAlertas.Columns["PRODUCTO"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dgvAlertas.Columns["ACCION"].FillWeight = 180;
                dgvAlertas.Columns["ACCION"].MinimumWidth = 112;
                dgvAlertas.Columns["ACCION"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dgvAlertas.Columns["ESTADO_ALERTA"].MinimumWidth = 100;
                dgvAlertas.Columns["DIAS_PARA_VENCER"].FillWeight = 50;
                dgvAlertas.Columns["STOCK_LOTE"].FillWeight = 55;


                lblActualizado.Text = "Actualizado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            }
            catch (SqlException ex)
            {
                MessageBox.Show("No se pudo leer la base BD_VENTAS:\n" + ex.Message +
                                "\n\n¿Ejecutaste el script script_ventas_completo.sql y el nombre del servidor en Conexion.cs es correcto?",
                                "Dashboard");
            }
        }

        // ---------- Graficos ----------

        private Color ColorEstado(string estado)
        {
            switch (estado.Trim())
            {
                case "VIGENTE": return Color.SeaGreen;
                case "POR VENCER": return Color.Gold;
                case "CRITICO": return Color.DarkOrange;
                case "VENCIDO": return Color.IndianRed;
                case "CONTAMINADO": return Color.Purple;
                default: return Color.SlateGray;
            }
        }

        private void Dibujar(Chart ch, string titulo, DataTable dt, SeriesChartType tipo, bool dinero, bool coloresEstado)
        {
            ch.Series.Clear();
            ch.Titles.Clear();
            ch.Titles.Add(new Title(titulo, Docking.Top, new Font("Segoe UI", 11, FontStyle.Bold), Color.FromArgb(40, 50, 70)));

            bool torta = (tipo == SeriesChartType.Pie || tipo == SeriesChartType.Doughnut);
            ch.Legends[0].Enabled = torta;

            if (dt.Rows.Count == 0)
            {
                ch.Titles.Add(new Title("(sin datos)", Docking.Top, new Font("Segoe UI", 9), Color.Gray));
                return;
            }

            Series serie = new Series("datos");
            serie.ChartType = tipo;
            serie.IsValueShownAsLabel = true;
            serie.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            if (torta) serie.Label = "#PERCENT{P0}";
            else serie.Label = dinero ? "S/ #VAL{N2}" : "#VAL{N0}";
            if (!torta) serie["PointWidth"] = "0.6";

            int i = 0;
            foreach (DataRow r in dt.Rows)
            {
                string etiqueta = r["etiqueta"].ToString().Trim();
                double valor = Convert.ToDouble(r["valor"]);
                int p = serie.Points.AddXY(etiqueta, valor);

                if (coloresEstado) serie.Points[p].Color = ColorEstado(etiqueta);
                else serie.Points[p].Color = PALETA[i % PALETA.Length];

                if (torta)
                {
                    string monto = dinero ? "S/ " + valor.ToString("N2") : valor.ToString("N0");
                    serie.Points[p].LegendText = etiqueta + "  (" + monto + ")";
                }
                i++;
            }

            ch.ChartAreas[0].AxisX.IsReversed = (tipo == SeriesChartType.Bar);   // el mayor arriba
            ch.Series.Add(serie);
        }

        // ---------- Tabla de alertas ----------

        private void dgvAlertas_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            object v = dgvAlertas.Rows[e.RowIndex].Cells["ESTADO_ALERTA"].Value;
            if (v == null) return;

            Color fondo;
            switch (v.ToString().Trim())
            {
                case "VENCIDO":
                case "CONTAMINADO":
                    fondo = Color.FromArgb(255, 221, 223);
                    break;
                case "CRITICO":
                    fondo = Color.FromArgb(255, 218, 166);
                    break;
                case "POR VENCER":
                    fondo = Color.FromArgb(255, 249, 196);
                    break;
                default:
                    return;
            }

            e.CellStyle.BackColor = fondo;
            e.CellStyle.SelectionBackColor = ControlPaint.Dark(fondo, 0.12f);
            e.CellStyle.SelectionForeColor = Color.Black;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            //
            // FrmDashboard
            //
            this.ClientSize = new System.Drawing.Size(1062, 542);
            this.Name = "FrmDashboard";
            this.Load += new System.EventHandler(this.FrmDashboard_Load_1);
            this.ResumeLayout(false);
        }

        private void FrmDashboard_Load_1(object sender, EventArgs e)
        {
        }
    }
}