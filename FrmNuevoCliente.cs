using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VentasDashboard
{
    internal sealed class FrmNuevoCliente : Form
    {
        private readonly DashboardDatos datos;
        private readonly TextBox documento = new TextBox { MaxLength = 11 };
        private readonly TextBox nombre = new TextBox { MaxLength = 100 };
        private readonly TextBox telefono = new TextBox { MaxLength = 15 };
        private readonly TextBox direccion = new TextBox { MaxLength = 150 };
        private readonly ComboBox distrito = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

        private readonly Label estado = new Label { AutoSize = true, MaximumSize = new Size(525, 0) };
        private readonly Button buscar = new Button { Text = "Buscar", Dock = DockStyle.Fill };
        private readonly Timer pausa = new Timer { Interval = 700 };
        private int revision;
        private string nombreAutocompletado;
        private string direccionAutocompletada;

        internal int ClienteId { get; private set; }

        internal FrmNuevoCliente(DashboardDatos datos)
        {
            this.datos = datos;
            Text = "Nuevo cliente";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(580, 300);

            var campos = new TableLayoutPanel
            {
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var entrada = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
            entrada.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            entrada.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            documento.Dock = DockStyle.Fill;
            entrada.Controls.Add(documento, 0, 0);
            entrada.Controls.Add(buscar, 1, 0);
            AgregarCampo(campos, "DNI / RUC", entrada);
            buscar.Click += async (sender, args) => await BuscarAsync(true);
            documento.KeyDown += async (sender, args) =>
            {
                if (args.KeyCode != Keys.Enter)
                    return;
                args.SuppressKeyPress = true;
                await BuscarAsync(true);
            };
            documento.TextChanged += (sender, args) =>
            {
                revision++;
                if (nombre.Text == nombreAutocompletado)
                    nombre.Clear();
                if (direccion.Text == direccionAutocompletada)
                    direccion.Clear();
                nombreAutocompletado = null;
                direccionAutocompletada = null;
                buscar.Enabled = true;
                estado.Text = "";
                pausa.Stop();
                if (ConsultaDocumento.Valido(documento.Text.Trim()))
                    pausa.Start();
            };
            pausa.Tick += async (sender, args) => await BuscarAsync(false);
            Disposed += (sender, args) => pausa.Dispose();
            AgregarCampo(campos, "Nombre o razón social", nombre);
            AgregarCampo(campos, "Teléfono", telefono);
            AgregarCampo(campos, "Dirección", direccion);
            AgregarCampo(campos, "Distrito", distrito);

            distrito.DisplayMember = "NOMBRE";
            distrito.ValueMember = "ID";
            distrito.DataSource = datos.Distritos();

            int filaEstado = campos.RowCount++;
            campos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            campos.Controls.Add(estado, 0, filaEstado);
            campos.SetColumnSpan(estado, 2);

            var guardar = new Button { Text = "Guardar cliente", AutoSize = true };
            guardar.Click += Guardar;
            var cancelar = new Button
            {
                Text = "Cancelar",
                AutoSize = true,
                DialogResult = DialogResult.Cancel
            };
            var acciones = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                AutoSize = true
            };
            acciones.Controls.Add(guardar);
            acciones.Controls.Add(cancelar);
            int fila = campos.RowCount++;
            campos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            campos.Controls.Add(acciones, 0, fila);
            campos.SetColumnSpan(acciones, 2);
            Controls.Add(campos);
            AcceptButton = guardar;
            CancelButton = cancelar;
            Shown += (sender, args) =>
            {
                distrito.SelectedIndex = -1;
                documento.Focus();
            };
        }

        private static void AgregarCampo(TableLayoutPanel campos, string texto, Control control)
        {
            int fila = campos.RowCount++;
            campos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            campos.Controls.Add(new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left }, 0, fila);
            control.Dock = DockStyle.Fill;
            campos.Controls.Add(control, 1, fila);
        }

        private async Task BuscarAsync(bool manual)
        {
            pausa.Stop();
            string numero = documento.Text.Trim();
            if (!buscar.Enabled)
                return;
            if (!ConsultaDocumento.Valido(numero))
            {
                if (manual)
                    estado.Text = "Escribe un DNI de 8 dígitos o un RUC de 11 dígitos.";
                return;
            }

            int consulta = ++revision;
            string nombreAnterior = nombre.Text;
            string direccionAnterior = direccion.Text;
            buscar.Enabled = false;
            estado.Text = "Buscando…";
            try
            {
                bool existe = await Task.Run(() => datos.ExisteCliente(numero));
                if (IsDisposed || consulta != revision)
                    return;
                if (existe)
                {
                    estado.Text = "Este DNI o RUC ya está registrado. Selecciona el cliente existente.";
                    return;
                }

                var resultado = await ConsultaDocumento.BuscarAsync(numero);
                if (IsDisposed || consulta != revision)
                    return;

                if (nombre.Text == nombreAnterior)
                    nombre.Text = nombreAutocompletado = Limitar(resultado.Nombre, nombre.MaxLength);
                if (direccion.Text == direccionAnterior && resultado.Direccion.Length > 0)
                    direccion.Text = direccionAutocompletada = Limitar(resultado.Direccion, direccion.MaxLength);
                estado.Text = "Datos encontrados. Revisa y completa los campos.";
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException || ex is SqlException
                || ex is OperationCanceledException || ex is InvalidOperationException || ex is ArgumentException
                || ex is FormatException)
            {
                if (!IsDisposed && consulta == revision)
                    estado.Text = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CHANTA_DNI_TOKEN"))
                        ? "Configura CHANTA_DNI_TOKEN o ingresa los datos manualmente."
                        : "No se pudo completar la búsqueda. Puedes ingresar los datos manualmente.";
            }
            finally
            {
                if (!IsDisposed && consulta == revision)
                    buscar.Enabled = true;
            }
        }

        private static string Limitar(string texto, int maximo)
        {
            return texto.Length <= maximo ? texto : texto.Substring(0, maximo);
        }

        private void Guardar(object sender, EventArgs e)
        {
            string numero = documento.Text.Trim();
            if (!ConsultaDocumento.Valido(numero))
            {
                MessageBox.Show(this, "Escribe un DNI de 8 dígitos o un RUC de 11 dígitos.", Text);
                documento.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(nombre.Text) || string.IsNullOrWhiteSpace(telefono.Text)
                || string.IsNullOrWhiteSpace(direccion.Text) || !(distrito.SelectedValue is int distritoId))
            {
                MessageBox.Show(this, "Completa el nombre, teléfono, dirección y distrito.", Text);
                return;
            }

            try
            {
                ClienteId = datos.RegistrarCliente(numero, nombre.Text.Trim(),
                    telefono.Text.Trim(), direccion.Text.Trim(), distritoId);
                DialogResult = DialogResult.OK;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (ex.Number == 50008)
                    documento.Focus();
            }
        }
    }
}
