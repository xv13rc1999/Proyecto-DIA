namespace Taller.UI {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Core;
    using Core.Busquedas;
    using Proyecto.Core.Models;
    using Proyecto.Core.Services;
    using EstadoDeLaReparacion = Proyecto.Core.Models.Enum.EstadoReparacion;


    /// <summary>
    /// Gestión de reparaciones: altas, bajas y modificaciones, con la búsqueda
    /// integrada encima de la tabla (texto, cliente, trabajador, estado y fechas).
    /// La búsqueda reutiliza el <see cref="Buscador"/> de la parte de Búsquedas;
    /// el filtro por estado es la consulta que pide el enunciado.
    /// </summary>
    public partial class ReparacionesWindow: Window {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public ReparacionesWindow()
            : this( new RegistroClientes(), new ContenedorDatos(), new GestorReparaciones( new List<Reparacion>() ) )
        {
        }

        /// <summary>Crea la ventana sobre los datos de las partes de la fase 1.</summary>
        /// <param name="clientes">Los clientes (parte de Clientes).</param>
        /// <param name="personal">El personal (parte de Personal).</param>
        /// <param name="reparaciones">Las reparaciones (parte de Reparaciones).</param>
        public ReparacionesWindow(RegistroClientes clientes, ContenedorDatos personal, GestorReparaciones reparaciones)
        {
            InitializeComponent();

            this.clientes = clientes;
            this.personal = personal;
            this.reparaciones = reparaciones;

            this.GetControl<MenuItem>( "OpNueva" ).Click += (_, _) => this.OnNueva();
            this.GetControl<MenuItem>( "OpModificar" ).Click += (_, _) => this.OnModificar();
            this.GetControl<MenuItem>( "OpTerminar" ).Click += (_, _) => this.OnTerminar();
            this.GetControl<MenuItem>( "OpEliminar" ).Click += (_, _) => this.OnEliminar();
            this.GetControl<MenuItem>( "OpCerrar" ).Click += (_, _) => this.Close();
            this.GetControl<Button>( "BtNueva" ).Click += (_, _) => this.OnNueva();
            this.GetControl<Button>( "BtModificar" ).Click += (_, _) => this.OnModificar();
            this.GetControl<Button>( "BtTerminar" ).Click += (_, _) => this.OnTerminar();
            this.GetControl<Button>( "BtEliminar" ).Click += (_, _) => this.OnEliminar();

            // Búsqueda en vivo (parte de Búsquedas): filtra la misma tabla en la que se gestiona
            this.GetControl<TextBox>( "EdTexto" ).KeyUp += (_, _) => this.ActualizaReparaciones( null );
            this.GetControl<TextBox>( "EdCliente" ).KeyUp += (_, _) => this.ActualizaReparaciones( null );
            this.GetControl<TextBox>( "EdEmpleado" ).KeyUp += (_, _) => this.ActualizaReparaciones( null );
            this.GetControl<ComboBox>( "CbEstado" ).SelectionChanged += (_, _) => this.ActualizaReparaciones( null );
            this.GetControl<CalendarDatePicker>( "DpDesde" ).SelectedDateChanged += (_, _) => this.ActualizaReparaciones( null );
            this.GetControl<CalendarDatePicker>( "DpHasta" ).SelectedDateChanged += (_, _) => this.ActualizaReparaciones( null );
            this.GetControl<Button>( "BtLimpiar" ).Click += (_, _) => this.OnLimpiar();

            this.GetControl<DataGrid>( "DtReparaciones" ).DoubleTapped += (_, _) => this.OnModificar();

            this.ActualizaReparaciones( null );
        }

        /// <summary>Carga el XAML y centra la ventana sobre la principal.</summary>
        void InitializeComponent()
        {
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            AvaloniaXamlLoader.Load( this );
        }

        /// <summary>Obtiene la reparación seleccionada en la tabla, o null.</summary>
        Reparacion? ReparacionSeleccionada =>
            this.GetControl<DataGrid>( "DtReparaciones" ).SelectedItem as Reparacion;

        /// <summary>Da de alta una reparación nueva.</summary>
        async void OnNueva()
        {
            if ( !this.clientes.All.Any()
              || this.personal.ListaPersonal.Count == 0 )
            {
                await MensajeDlg.Avisa( this, "Nueva reparación",
                                        "Antes hay que dar de alta al menos un cliente y un empleado." );
                return;
            }

            var dlg = new ReparacionDlg( this.clientes, this.personal, null, null );
            await dlg.ShowDialog( this );

            if ( dlg.Aceptado ) {
                var reparacion = dlg.CreaReparacion();

                this.reparaciones.Alta( reparacion );
                this.ActualizaReparaciones( reparacion );
                this.Informa( $"Reparación '{reparacion.Asunto}' dada de alta." );
            }
        }

        /// <summary>Modifica la reparación seleccionada.</summary>
        async void OnModificar()
        {
            Reparacion? reparacion = this.ReparacionSeleccionada;

            if ( reparacion is null ) {
                this.Informa( "Selecciona antes una reparación." );
                return;
            }

            var dlg = new ReparacionDlg( this.clientes, this.personal, reparacion, null );
            await dlg.ShowDialog( this );

            if ( dlg.Aceptado ) {
                dlg.AplicaA( reparacion );
                this.reparaciones.Modificacion( reparacion );
                this.ActualizaReparaciones( reparacion );
                this.Informa( $"Reparación '{reparacion.Asunto}' modificada." );
            }
        }

        /// <summary>Marca la reparación seleccionada como terminada hoy.</summary>
        async void OnTerminar()
        {
            Reparacion? reparacion = this.ReparacionSeleccionada;

            if ( reparacion is null ) {
                this.Informa( "Selecciona antes una reparación." );
                return;
            }

            if ( reparacion.Estado == EstadoDeLaReparacion.Terminada ) {
                this.Informa( "Esa reparación ya está terminada." );
                return;
            }

            if ( DateTime.Today < reparacion.FechaInicial.Date ) {
                await MensajeDlg.Avisa( this, "No se puede terminar",
                                        "La reparación empieza en una fecha posterior a hoy." );
                return;
            }

            reparacion.FechaFinal = DateTime.Today;
            reparacion.Estado = EstadoDeLaReparacion.Terminada;
            this.ActualizaReparaciones( reparacion );
            this.Informa( $"Reparación '{reparacion.Asunto}' terminada." );
        }

        /// <summary>Elimina la reparación seleccionada, tras confirmarlo.</summary>
        async void OnEliminar()
        {
            Reparacion? reparacion = this.ReparacionSeleccionada;

            if ( reparacion is null ) {
                this.Informa( "Selecciona antes una reparación." );
                return;
            }

            if ( await MensajeDlg.Pregunta( this, "Eliminar reparación",
                                            $"¿Eliminar la reparación '{reparacion.Asunto}' de {reparacion.Cliente.Nombre}?" ) )
            {
                this.reparaciones.Baja( reparacion.Id );
                this.ActualizaReparaciones( null );
                this.Informa( "Reparación eliminada." );
            }
        }

        /// <summary>Vacía todos los criterios de búsqueda y vuelve a mostrar todo.</summary>
        void OnLimpiar()
        {
            this.GetControl<TextBox>( "EdTexto" ).Text = "";
            this.GetControl<TextBox>( "EdCliente" ).Text = "";
            this.GetControl<TextBox>( "EdEmpleado" ).Text = "";
            this.GetControl<ComboBox>( "CbEstado" ).SelectedIndex = 0;
            this.GetControl<CalendarDatePicker>( "DpDesde" ).SelectedDate = null;
            this.GetControl<CalendarDatePicker>( "DpHasta" ).SelectedDate = null;
            this.ActualizaReparaciones( null );
        }

        /// <summary>
        /// Vuelve a cargar la tabla con las reparaciones que cumplen los criterios
        /// de búsqueda, de la más reciente a la más antigua.
        /// </summary>
        /// <param name="aSeleccionar">La reparación a dejar seleccionada, o null.</param>
        void ActualizaReparaciones(Reparacion? aSeleccionar)
        {
            var dtReparaciones = this.GetControl<DataGrid>( "DtReparaciones" );
            var filtro = new FiltroReparaciones();

            filtro.Texto = this.GetControl<TextBox>( "EdTexto" ).Text ?? "";
            filtro.Cliente = this.GetControl<TextBox>( "EdCliente" ).Text ?? "";
            filtro.Empleado = this.GetControl<TextBox>( "EdEmpleado" ).Text ?? "";
            filtro.Desde = this.GetControl<CalendarDatePicker>( "DpDesde" ).SelectedDate;
            filtro.Hasta = this.GetControl<CalendarDatePicker>( "DpHasta" ).SelectedDate;

            switch ( this.GetControl<ComboBox>( "CbEstado" ).SelectedIndex ) {
                case 1: filtro.Estado = EstadoReparacion.Pendientes;
                    break;
                case 2: filtro.Estado = EstadoReparacion.Terminadas;
                    break;
                default: filtro.Estado = EstadoReparacion.Todas;
                    break;
            }

            var reparaciones = new Buscador( this.clientes.All, this.personal.ListaPersonal, this.reparaciones.Todas ).BuscaReparaciones( filtro );

            dtReparaciones.ItemsSource = reparaciones;
            dtReparaciones.SelectedItem = aSeleccionar;
            this.Informa( $"{reparaciones.Count} de {this.reparaciones.Todas.Count()} reparación(es)." );
        }

        /// <summary>Muestra un mensaje en la barra inferior.</summary>
        /// <param name="mensaje">El mensaje.</param>
        void Informa(string mensaje)
        {
            this.GetControl<Label>( "LblInfo" ).Content = mensaje;
        }

        /// <summary>Los clientes (parte de Clientes).</summary>
        readonly RegistroClientes clientes;

        /// <summary>El personal (parte de Personal).</summary>
        readonly ContenedorDatos personal;

        /// <summary>Las reparaciones (parte de Reparaciones).</summary>
        readonly GestorReparaciones reparaciones;

    }
}
