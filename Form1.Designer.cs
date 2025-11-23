namespace Simafich2
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.listBoxClientes = new System.Windows.Forms.ListBox();
            this.listBoxFacturas = new System.Windows.Forms.ListBox();
            this.btnAgregarCliente = new System.Windows.Forms.Button();
            this.btnAgregarFactura = new System.Windows.Forms.Button();
            this.btnVerFactura = new System.Windows.Forms.Button();
            this.btnQuitarCliente = new System.Windows.Forms.Button();
            this.btnBorrarFactura = new System.Windows.Forms.Button();
            this.comboEntornos = new System.Windows.Forms.ComboBox();
            this.btnCrearEntorno = new System.Windows.Forms.Button();
            this.btnModificarEntorno = new System.Windows.Forms.Button();
            this.btnEliminarEntorno = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // listBoxClientes
            // 
            this.listBoxClientes.FormattingEnabled = true;
            this.listBoxClientes.Location = new System.Drawing.Point(12, 12);
            this.listBoxClientes.Size = new System.Drawing.Size(250, 300);
            this.listBoxClientes.TabIndex = 0;
            // 
            // listBoxFacturas
            // 
            this.listBoxFacturas.FormattingEnabled = true;
            this.listBoxFacturas.Location = new System.Drawing.Point(270, 12);
            this.listBoxFacturas.Size = new System.Drawing.Size(250, 300);
            this.listBoxFacturas.TabIndex = 1;
            // 
            // btnAgregarCliente
            // 
            this.btnAgregarCliente.Location = new System.Drawing.Point(12, 320);
            this.btnAgregarCliente.Size = new System.Drawing.Size(120, 30);
            this.btnAgregarCliente.Text = "Agregar Cliente";
            this.btnAgregarCliente.TabIndex = 2;
            // 
            // btnAgregarFactura
            // 
            this.btnAgregarFactura.Location = new System.Drawing.Point(270, 320);
            this.btnAgregarFactura.Size = new System.Drawing.Size(120, 30);
            this.btnAgregarFactura.Text = "Agregar Factura";
            this.btnAgregarFactura.TabIndex = 3;
            // 
            // btnVerFactura
            // 
            this.btnVerFactura.Location = new System.Drawing.Point(400, 320);
            this.btnVerFactura.Size = new System.Drawing.Size(120, 30);
            this.btnVerFactura.Text = "Ver Factura";
            this.btnVerFactura.TabIndex = 4;
            // 
            // btnQuitarCliente
            // 
            this.btnQuitarCliente.Location = new System.Drawing.Point(140, 320);
            this.btnQuitarCliente.Size = new System.Drawing.Size(120, 30);
            this.btnQuitarCliente.Text = "Quitar Cliente";
            this.btnQuitarCliente.TabIndex = 5;
            // 
            // btnBorrarFactura
            // 
            this.btnBorrarFactura.Location = new System.Drawing.Point(530, 320);
            this.btnBorrarFactura.Size = new System.Drawing.Size(120, 30);
            this.btnBorrarFactura.Text = "Borrar Factura";
            this.btnBorrarFactura.TabIndex = 6;
            // 
            // comboEntornos
            // 
            this.comboEntornos.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboEntornos.FormattingEnabled = true;
            this.comboEntornos.Location = new System.Drawing.Point(12, 360);
            this.comboEntornos.Name = "comboEntornos";
            this.comboEntornos.Size = new System.Drawing.Size(250, 24);
            this.comboEntornos.TabIndex = 7;
            // 
            // btnCrearEntorno
            // 
            this.btnCrearEntorno.Location = new System.Drawing.Point(270, 360);
            this.btnCrearEntorno.Size = new System.Drawing.Size(120, 30);
            this.btnCrearEntorno.Text = "Crear Entorno";
            this.btnCrearEntorno.TabIndex = 8;
            // 
            // btnModificarEntorno
            // 
            this.btnModificarEntorno.Location = new System.Drawing.Point(400, 360);
            this.btnModificarEntorno.Size = new System.Drawing.Size(120, 30);
            this.btnModificarEntorno.Text = "Modificar Entorno";
            this.btnModificarEntorno.TabIndex = 9;
            // 
            // btnEliminarEntorno
            // 
            this.btnEliminarEntorno.Location = new System.Drawing.Point(530, 360);
            this.btnEliminarEntorno.Size = new System.Drawing.Size(120, 30);
            this.btnEliminarEntorno.Text = "Eliminar Entorno";
            this.btnEliminarEntorno.TabIndex = 10;
            // 
            // Form1
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(660, 400);
            this.Controls.Add(this.btnEliminarEntorno);
            this.Controls.Add(this.btnModificarEntorno);
            this.Controls.Add(this.btnCrearEntorno);
            this.Controls.Add(this.comboEntornos);
            this.Controls.Add(this.listBoxClientes);
            this.Controls.Add(this.listBoxFacturas);
            this.Controls.Add(this.btnAgregarCliente);
            this.Controls.Add(this.btnAgregarFactura);
            this.Controls.Add(this.btnVerFactura);
            this.Controls.Add(this.btnQuitarCliente);
            this.Controls.Add(this.btnBorrarFactura);
            this.Text = "Simafich2.0 - Facturación Telimagen";
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.ListBox listBoxClientes;
        private System.Windows.Forms.ListBox listBoxFacturas;
        private System.Windows.Forms.Button btnAgregarCliente;
        private System.Windows.Forms.Button btnAgregarFactura;
        private System.Windows.Forms.Button btnVerFactura;
        private System.Windows.Forms.Button btnQuitarCliente;
        private System.Windows.Forms.Button btnBorrarFactura;
        private System.Windows.Forms.ComboBox comboEntornos;
        private System.Windows.Forms.Button btnCrearEntorno;
        private System.Windows.Forms.Button btnModificarEntorno;
        private System.Windows.Forms.Button btnEliminarEntorno;
    }
}
