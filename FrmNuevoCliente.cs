using System;
using System.Data.SqlClient;
using System.Drawing;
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
            ClientSize = new Size(550, 270);

            var campos = new TableLayoutPanel
            {
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AgregarCampo(campos, "DNI / RUC", documento);
            AgregarCampo(campos, "Nombre o razón social", nombre);
            AgregarCampo(campos, "Teléfono", telefono);
            AgregarCampo(campos, "Dirección", direccion);
            AgregarCampo(campos, "Distrito", distrito);

            distrito.DisplayMember = "NOMBRE";
            distrito.ValueMember = "ID";
            distrito.DataSource = datos.Distritos();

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

        private void Guardar(object sender, EventArgs e)
        {
            string numero = documento.Text.Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(numero, @"\A(?:[0-9]{8}|[0-9]{11})\z"))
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
