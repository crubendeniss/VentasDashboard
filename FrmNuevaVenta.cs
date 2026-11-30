using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace VentasDashboard
{
    internal sealed class FrmNuevaVenta : Form
    {
        private readonly DashboardDatos datos;
        private readonly Guid solicitudId = Guid.NewGuid();
        private readonly ComboBox cliente = CrearSelector();
        private readonly ComboBox vendedor = CrearSelector();
        private readonly ComboBox pago = CrearSelector();
        private readonly ComboBox comprobante = CrearSelector();
        private readonly ComboBox producto = CrearSelector();
        private readonly ComboBox lote = CrearSelector();

        private readonly NumericUpDown cantidad = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 1,
            Value = 1,
            Dock = DockStyle.Fill
        };

        private readonly Label importe = new Label { AutoSize = true };
        private readonly Button guardar = new Button
        {
            Text = "Guardar venta",
            AutoSize = true
        };

        private readonly TableLayoutPanel campos = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(16)
        };

        private readonly DataTable lotes;

        public int VentaId { get; private set; }

        public FrmNuevaVenta(DashboardDatos datos)
        {
            this.datos = datos;

            Text = "Nueva venta";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(570, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Font;

            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AgregarCampo("Cliente", cliente);
            AgregarCampo("Vendedor", vendedor);
            AgregarCampo("Medio de pago", pago);
            AgregarCampo("Comprobante", comprobante);
            AgregarCampo("Producto", producto);
            AgregarCampo("Lote", lote);
            AgregarCampo("Cantidad", cantidad);
            AgregarCampo("Importe", importe);

            var cancelar = new Button
            {
                Text = "Cancelar",
                AutoSize = true,
                DialogResult = DialogResult.Cancel
            };

            var botones = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(12, 0, 12, 8),
                FlowDirection = FlowDirection.RightToLeft
            };
            botones.Controls.Add(guardar);
            botones.Controls.Add(cancelar);

            Controls.Add(campos);
            Controls.Add(botones);
            AcceptButton = guardar;
            CancelButton = cancelar;

            DataSet catalogos = datos.CatalogosVenta();
            lotes = catalogos.Tables[3];

            Enlazar(cliente, catalogos.Tables[0], "NOMBRE", "ID");
            Enlazar(vendedor, catalogos.Tables[1], "NOMBRE", "ID");
            Enlazar(pago, catalogos.Tables[2], "NOMBRE", "ID");

            comprobante.Items.AddRange(new object[] { "Boleta", "Factura" });
            comprobante.SelectedIndex = 0;

            DataTable productos = lotes.DefaultView.ToTable(
                true, "PRODUCTO_ID", "PRODUCTO");
            Enlazar(producto, productos, "PRODUCTO", "PRODUCTO_ID");

            producto.SelectedIndexChanged += (sender, e) => CargarLotes();
            lote.SelectedIndexChanged += (sender, e) => ActualizarImporte();
            cantidad.ValueChanged += (sender, e) => ActualizarImporte();
            guardar.Click += Guardar;
            Shown += (sender, e) => CargarLotes();
        }

        private static ComboBox CrearSelector()
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill
            };
        }

        private static void Enlazar(ComboBox selector, object origen,
            string texto, string valor)
        {
            selector.DisplayMember = texto;
            selector.ValueMember = valor;
            selector.DataSource = origen;
        }

        private void AgregarCampo(string nombre, Control control)
        {
            int fila = campos.RowCount++;
            campos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            campos.Controls.Add(new Label
            {
                Text = nombre,
                AutoSize = true,
                Anchor = AnchorStyles.Left
            }, 0, fila);
            campos.Controls.Add(control, 1, fila);
        }

        private void CargarLotes()
        {
            string filtro = producto.SelectedValue is int id
                ? "PRODUCTO_ID = " + id
                : "1 = 0";

            var disponibles = new DataView(
                lotes, filtro, "VENCE ASC, ID ASC", DataViewRowState.CurrentRows);
            Enlazar(lote, disponibles, "ETIQUETA", "ID");
            ActualizarImporte();
        }

        private void ActualizarImporte()
        {
            var fila = lote.SelectedItem as DataRowView;
            cantidad.Enabled = fila != null;
            guardar.Enabled = fila != null &&
                cliente.SelectedValue is int &&
                vendedor.SelectedValue is int &&
                pago.SelectedValue is int;

            if (fila == null)
            {
                importe.Text = "No hay lotes disponibles para este producto.";
                return;
            }

            cantidad.Maximum = (int)fila["STOCK_LOTE"];
            decimal precio = (decimal)fila["PRECIO"];
            importe.Text = $"S/ {precio * cantidad.Value:N2}";
        }

        private void Guardar(object sender, EventArgs e)
        {
            if (!guardar.Enabled || !(lote.SelectedItem is DataRowView fila))
                return;

            try
            {
                VentaId = datos.RegistrarVenta(
                    solicitudId,
                    (int)cliente.SelectedValue,
                    (int)vendedor.SelectedValue,
                    (int)pago.SelectedValue,
                    (string)comprobante.SelectedItem,
                    (int)lote.SelectedValue,
                    (int)cantidad.Value,
                    (decimal)fila["PRECIO"]);

                DialogResult = DialogResult.OK;
            }
            catch (SqlException ex) when (ex.Number >= 50002 && ex.Number <= 50007)
            {
                MessageBox.Show(this, ex.Message, "Revisa la venta");
            }
            catch (SqlException ex) when (ex.Number == 2812)
            {
                MessageBox.Show(this, "Ejecuta el SQL del paso 1 en la base que usa el dashboard.",
                    "Falta el procedimiento de registro");
            }
            catch (SqlException ex)
            {
                campos.Enabled = false;
                MessageBox.Show(this,
                    "No se pudo confirmar el resultado. Pulsa Guardar venta para reintentar la misma solicitud."
                    + Environment.NewLine + ex.Message, "Nueva venta");
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // FrmNuevaVenta
            // 
            this.ClientSize = new System.Drawing.Size(794, 593);
            this.Name = "FrmNuevaVenta";
            this.ResumeLayout(false);

        }
    }
}