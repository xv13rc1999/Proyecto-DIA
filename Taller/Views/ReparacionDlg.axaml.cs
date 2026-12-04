namespace TallerApp {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Taller.Core;
    using Proyecto.Core.Models;
    using Proyecto.Core.Models.Enum;


    /// <summary>
    /// Diálogo para dar de alta o modificar una <see cref="Reparacion"/> (parte de Reparaciones).
    /// El cliente y el trabajador se eligen de una lista con los que ya existen,
    /// así que no hace falta recordar ni teclear ningún DNI.
    /// Comprueba los datos antes de cerrarse.
    /// </summary>
    public partial class ReparacionDlg: Window {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public ReparacionDlg()
            : this( new RegistroClientes(), new ContenedorDatos(), null, null )
        {
        }

        /// <summary>Crea el diálogo.</summary>
        /// <param name="clientes">Los clientes que se ofrecen (parte de Clientes).</param>
        /// <param name="personal">El personal que se ofrece (parte de Personal).</param>
        /// <param name="reparacion">La reparación a modificar, o null para un alta.</param>
        /// <param name="clientePorDefecto">En un alta, el cliente ya elegido (o null).</param>
        public ReparacionDlg(RegistroClientes clientes, ContenedorDatos personal, Reparacion? reparacion, Cliente? clientePorDefecto)
        {
            InitializeComponent();

            this.Title = reparacion is null ? "Nueva reparación" : "Modificar reparación";
            this.clientes = clientes.All.OrderBy( c => c.Nombre ).ToList();
            this.personal = personal.ListaPersonal.OrderBy( p => p.Nombre ).ToList();

            var cbCliente = this.GetControl<ComboBox>( "CbCliente" );
            var cbEmpleado = this.GetControl<ComboBox>( "CbEmpleado" );
            var dpInicio = this.GetControl<CalendarDatePicker>( "DpInicio" );
            var dpFin = this.GetControl<CalendarDatePicker>( "DpFin" );

            this.GetControl<Button>( "BtGuardar" ).Click += (_, _) => this.OnGuardar();
            this.GetControl<Button>( "BtCancelar" ).Click += (_, _) => this.Close();

            // Cada ComboBox muestra los objetos con su ToString()
            cbCliente.ItemsSource = this.clientes;
            cbEmpleado.ItemsSource = this.personal;

            if ( reparacion is null ) {
                cbCliente.SelectedItem = clientePorDefecto;
                dpInicio.SelectedDate = DateTime.Today;
            } else {
                cbCliente.SelectedItem = reparacion.Cliente;
                cbEmpleado.SelectedItem = reparacion.TrabajadorEncargado;
                this.GetControl<TextBox>( "EdAsunto" ).Text = reparacion.Asunto;
                this.GetControl<TextBox>( "EdNotas" ).Text = reparacion.Notas;
                this.GetControl<ComboBox>( "CbEstado" ).SelectedIndex = (int) reparacion.Estado;
                dpInicio.SelectedDate = reparacion.FechaInicial;
                dpFin.SelectedDate = reparacion.FechaFinal;
            }

            this.Asunto = this.Notas = "";
        }

        /// <summary>Carga el XAML y centra el diálogo sobre la ventana que lo abre.</summary>
        void InitializeComponent()
        {
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            AvaloniaXamlLoader.Load( this );
        }

        /// <summary>Comprueba los datos; si son correctos, los guarda y cierra.</summary>
        void OnGuardar()
        {
            var cliente = this.GetControl<ComboBox>( "CbCliente" ).SelectedItem as Cliente;
            var trabajador = this.GetControl<ComboBox>( "CbEmpleado" ).SelectedItem as Personal;
            string asunto = ( this.GetControl<TextBox>( "EdAsunto" ).Text ?? "" ).Trim();
            DateTime? inicio = this.GetControl<CalendarDatePicker>( "DpInicio" ).SelectedDate;
            DateTime? fin = this.GetControl<CalendarDatePicker>( "DpFin" ).SelectedDate;
            var estado = (EstadoReparacion) this.GetControl<ComboBox>( "CbEstado" ).SelectedIndex;
            string error = "";

            if ( cliente is null ) {
                error = "Elige el cliente.";
            }
            else
            if ( trabajador is null ) {
                error = "Elige el trabajador encargado.";
            }
            else
            if ( asunto.Length == 0 ) {
                error = "El asunto no puede estar vacío.";
            }
            else
            if ( inicio is null ) {
                error = "Indica la fecha de inicio.";
            }
            else
            if ( fin is not null && fin.Value.Date < inicio.Value.Date ) {
                error = "La fecha de fin no puede ser anterior a la de inicio.";
            }
            else
            if ( estado == EstadoReparacion.Terminada && fin is null ) {
                error = "Una reparación terminada necesita fecha de fin.";
            }

            this.GetControl<TextBlock>( "TbError" ).Text = error;

            if ( error.Length == 0 ) {
                this.Cliente = cliente;
                this.Trabajador = trabajador;
                this.Asunto = asunto;
                this.Inicio = inicio!.Value;
                this.Fin = fin;
                this.Estado = estado;
                this.Notas = this.GetControl<TextBox>( "EdNotas" ).Text ?? "";
                this.Aceptado = true;
                this.Close();
            }
        }

        /// <summary>
        /// Crea una reparación nueva con los datos introducidos.
        /// Su Id lo asigna GestorReparaciones.Alta().
        /// </summary>
        /// <returns>La nueva reparación.</returns>
        /// <exception cref="InvalidOperationException">Si el usuario no aceptó el diálogo.</exception>
        public Reparacion CreaReparacion()
        {
            this.ChkAceptado();
            return new Reparacion( 0, this.Trabajador, this.Cliente!, this.Asunto,
                                   this.Inicio, this.Fin, this.Notas, this.Estado );
        }

        /// <summary>Copia los datos introducidos en una reparación existente.</summary>
        /// <param name="r">La reparación a modificar.</param>
        /// <exception cref="InvalidOperationException">Si el usuario no aceptó el diálogo.</exception>
        public void AplicaA(Reparacion r)
        {
            this.ChkAceptado();
            r.Cliente = this.Cliente!;
            r.TrabajadorEncargado = this.Trabajador;
            r.Asunto = this.Asunto;
            r.FechaInicial = this.Inicio;
            r.FechaFinal = this.Fin;
            r.Notas = this.Notas;
            r.Estado = this.Estado;
        }

        /// <summary>Precondición de CreaReparacion y AplicaA: el diálogo se aceptó.</summary>
        /// <exception cref="InvalidOperationException">Si no se aceptó.</exception>
        void ChkAceptado()
        {
            if ( !this.Aceptado ) {
                throw new InvalidOperationException( "ReparacionDlg: el diálogo no se aceptó" );
            }
        }

        /// <summary>Obtiene si el usuario guardó (con datos válidos).</summary>
        public bool Aceptado { get; private set; }

        /// <summary>El cliente elegido.</summary>
        Cliente? Cliente { get; set; }

        /// <summary>El trabajador elegido.</summary>
        Personal? Trabajador { get; set; }

        /// <summary>El asunto introducido.</summary>
        string Asunto { get; set; }

        /// <summary>La fecha de inicio elegida.</summary>
        DateTime Inicio { get; set; }

        /// <summary>La fecha de fin elegida, o null.</summary>
        DateTime? Fin { get; set; }

        /// <summary>El estado elegido.</summary>
        EstadoReparacion Estado { get; set; }

        /// <summary>Las notas introducidas.</summary>
        string Notas { get; set; }

        /// <summary>Los clientes que se ofrecen, ordenados por nombre.</summary>
        readonly List<Cliente> clientes;

        /// <summary>El personal que se ofrece, ordenado por nombre.</summary>
        readonly List<Personal> personal;
    }
}
