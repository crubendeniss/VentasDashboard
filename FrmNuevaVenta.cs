using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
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

        private readonly Label subtotal = new Label { AutoSize = true };
        private readonly Label igv = new Label { AutoSize = true };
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

        private readonly TextBox filtroCliente = new TextBox { Dock = DockStyle.Fill, AccessibleName = "Filtrar por DNI, RUC o nombre" };
        private readonly TextBox filtroProducto = new TextBox { Dock = DockStyle.Fill, AccessibleName = "Filtrar por producto o lote" };
        private DataTable clientes;
        private readonly DataTable lotes;

        public int VentaId { get; private set; }

        public FrmNuevaVenta(DashboardDatos datos)
        {
            this.datos = datos;

            Text = "Nueva venta";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(650, 500);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Font;

            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AgregarCampo("Buscar cliente", filtroCliente);
            var selectorCliente = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Fill, AutoSize = true };
            selectorCliente.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            selectorCliente.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
            var nuevoCliente = new Button
            {
                Text = "+", AccessibleName = "Nuevo cliente", Dock = DockStyle.Fill, AutoSize = true
            };
            nuevoCliente.Click += AgregarCliente;
            selectorCliente.Controls.Add(cliente, 0, 0);
            selectorCliente.Controls.Add(nuevoCliente, 1, 0);
            AgregarCampo("Cliente", selectorCliente);
            AgregarCampo("Vendedor", vendedor);
            AgregarCampo("Medio de pago", pago);
            AgregarCampo("Tipo de comprobante", comprobante);
            AgregarCampo("Buscar producto o lote", filtroProducto);
            AgregarCampo("Producto", producto);
            AgregarCampo("Lote", lote);
            AgregarCampo("Cantidad", cantidad);
            AgregarCampo("Subtotal (op. gravada)", subtotal);
            AgregarCampo("IGV (18 %)", igv);
            AgregarCampo("Total a pagar", importe);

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

            clientes = catalogos.Tables[0];
            FiltrarClientes();
            Enlazar(vendedor, catalogos.Tables[1], "NOMBRE", "ID");
            Enlazar(pago, catalogos.Tables[2], "NOMBRE", "ID");

            comprobante.Items.AddRange(new object[] { "Boleta", "Factura" });
            comprobante.SelectedIndex = 0;

            FiltrarProductos();
            filtroCliente.TextChanged += (sender, e) => FiltrarClientes();
            filtroProducto.TextChanged += (sender, e) => FiltrarProductos();

            producto.SelectedIndexChanged += (sender, e) => CargarLotes();
            lote.SelectedIndexChanged += (sender, e) => ActualizarImporte();
            cantidad.ValueChanged += (sender, e) => ActualizarImporte();
            cantidad.TextChanged += (sender, e) => ActualizarImporte();
            cliente.SelectedValueChanged += (sender, e) => ActualizarImporte();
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

        private static bool Coincide(object valor, string filtro)
        {
            return CultureInfo.GetCultureInfo("es-PE").CompareInfo.IndexOf(
                Convert.ToString(valor), filtro, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        }

        private void FiltrarClientes()
        {
            object anterior = cliente.SelectedValue;
            string filtro = filtroCliente.Text.Trim();
            DataTable visibles = clientes.Clone();
            foreach (DataRow fila in clientes.Rows)
            {
                if (Coincide(fila["NOMBRE"], filtro) || Coincide(fila["DNI"], filtro))
                    visibles.ImportRow(fila);
            }
            Enlazar(cliente, visibles, "NOMBRE", "ID");
            if (anterior is int id && visibles.Select("ID = " + id).Length > 0)
                cliente.SelectedValue = id;

            ActualizarImporte();
        }

        private bool CoincideProducto(DataRow fila, string filtro)
        {
            return Coincide(fila["PRODUCTO"], filtro) || Coincide(fila["CODIGO_LOTE"], filtro);
        }

        private void FiltrarProductos()
        {
            object anterior = producto.SelectedValue;
            string filtro = filtroProducto.Text.Trim();
            DataTable coincidencias = lotes.Clone();
            foreach (DataRow fila in lotes.Rows)
            {
                if (CoincideProducto(fila, filtro))
                    coincidencias.ImportRow(fila);
            }
            DataTable productos = coincidencias.DefaultView.ToTable(true, "PRODUCTO_ID", "PRODUCTO");
            Enlazar(producto, productos, "PRODUCTO", "PRODUCTO_ID");
            if (anterior is int id && productos.Select("PRODUCTO_ID = " + id).Length > 0)
                producto.SelectedValue = id;

            CargarLotes();
        }

        private void CargarLotes()
        {
            var coincidencias = lotes.Clone();
            string filtro = filtroProducto.Text.Trim();
            if (producto.SelectedValue is int id)
            {
                foreach (DataRow fila in lotes.Rows)
                {
                    if ((int)fila["PRODUCTO_ID"] == id && CoincideProducto(fila, filtro))
                        coincidencias.ImportRow(fila);
                }
            }
            coincidencias.DefaultView.Sort = "VENCE ASC, ID ASC";
            Enlazar(lote, coincidencias.DefaultView, "ETIQUETA", "ID");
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
                subtotal.Text = igv.Text = "—";
                importe.Text = "No hay lotes disponibles para este producto.";
                return;
            }

            cantidad.Maximum = (int)fila["STOCK_LOTE"];
            decimal precio = (decimal)fila["PRECIO"];
            bool cantidadValida = int.TryParse(cantidad.Text, out int unidades)
                && unidades >= cantidad.Minimum && unidades <= cantidad.Maximum;
            guardar.Enabled = guardar.Enabled && cantidadValida;

            if (!cantidadValida)
            {
                subtotal.Text = igv.Text = importe.Text = "—";
                return;
            }

            decimal total = precio * unidades;
            decimal baseGravada = Math.Round(total / 1.18m, 2, MidpointRounding.AwayFromZero);
            subtotal.Text = $"S/ {baseGravada:N2}";
            igv.Text = $"S/ {total - baseGravada:N2}";
            importe.Text = $"S/ {total:N2}";
        }

        private void AgregarCliente(object sender, EventArgs e)
        {
            try
            {
                using (var formulario = new FrmNuevoCliente(datos))
                {
                    if (formulario.ShowDialog(this) != DialogResult.OK)
                        return;

                    clientes = datos.Clientes();
                    filtroCliente.Clear();
                    FiltrarClientes();
                    cliente.SelectedValue = formulario.ClienteId;
                    ActualizarImporte();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudo cargar la lista de clientes");
            }
        }

        private void Guardar(object sender, EventArgs e)
        {
            if (!guardar.Enabled || !(lote.SelectedItem is DataRowView fila)
                || !int.TryParse(cantidad.Text, out int unidades))
                return;

            bool permiteReintento = true;
            try
            {
                VentaId = datos.RegistrarVenta(
                    solicitudId,
                    (int)cliente.SelectedValue,
                    (int)vendedor.SelectedValue,
                    (int)pago.SelectedValue,
                    (string)comprobante.SelectedItem,
                    (int)lote.SelectedValue,
                    unidades,
                    (decimal)fila["PRECIO"],
                    out permiteReintento);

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
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "No se pudo registrar la venta");
            }
            catch (SqlException ex)
            {
                campos.Enabled = false;
                guardar.Enabled = permiteReintento;
                string instrucciones = permiteReintento
                    ? "Pulsa Guardar venta para reintentar la misma solicitud."
                    : "Comprueba en el dashboard o en SQL Server si se guardó antes de registrar otra venta.";
                MessageBox.Show(this, "No se pudo confirmar el resultado. " + instrucciones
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