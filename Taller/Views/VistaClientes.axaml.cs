namespace TallerApp {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Taller.Core;
    using Taller.Core.Busquedas;
    using Proyecto.Core.Models;
    using Proyecto.Core.Services;
    using EstadoDeLaReparacion = Proyecto.Core.Models.Enum.EstadoReparacion;


    /// <summary>
    /// Gestión de clientes: altas, bajas y modificaciones, con la búsqueda
    /// integrada encima de la tabla (parte de Búsquedas).
    /// Al seleccionar un cliente se ven sus reparaciones, y se le puede
    /// crear una nueva sin tener que buscarlo otra vez en otra vista.
    /// </summary>
    public partial class VistaClientes: UserControl {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public VistaClientes()
            : this( new RegistroClientes(), new ContenedorDatos(), new GestorReparaciones( new List<Reparacion>() ), () => { } )
        {
        }

        /// <summary>Crea la vista sobre los datos de las partes de la fase 1.</summary>
        /// <param name="clientes">Los clientes (parte de Clientes).</param>
        /// <param name="personal">El personal (parte de Personal).</param>
        /// <param name="reparaciones">Las reparaciones (parte de Reparaciones).</param>
        /// <param name="alCambiar">Lo que hay que hacer cuando cambian los datos.</param>
        public VistaClientes(RegistroClientes clientes, ContenedorDatos personal, GestorReparaciones reparaciones, Action alCambiar)
        {
            InitializeComponent();

            this.alCambiar = alCambiar;
            this.clientes = clientes;
            this.personal = personal;
            this.reparaciones = reparaciones;

            // Búsqueda en vivo (parte de Búsquedas): filtra la misma tabla en la que se gestiona
            this.GetControl<TextBox>( "EdTexto" ).KeyUp += (_, _) => this.ActualizaClientes( null );
            this.GetControl<ComboBox>( "CbCampo" ).SelectionChanged += (_, _) => this.ActualizaClientes( null );
            this.GetControl<Button>( "BtLimpiar" ).Click += (_, _) => this.OnLimpiar();

            var dtClientes = this.GetControl<DataGrid>( "DtClientes" );

            this.GetControl<Button>( "BtNuevo" ).Click += (_, _) => this.OnNuevo();
            this.GetControl<Button>( "BtModificar" ).Click += (_, _) => this.OnModificar();
            this.GetControl<Button>( "BtEliminar" ).Click += (_, _) => this.OnEliminar();
            this.GetControl<Button>( "BtNuevaReparacion" ).Click += (_, _) => this.OnNuevaReparacion();

            dtClientes.SelectionChanged += (_, _) => this.ActualizaReparaciones();
            dtClientes.DoubleTapped += (_, _) => this.OnModificar();

            this.ActualizaClientes( null );
        }

        /// <summary>Carga el XAML.</summary>
        void InitializeComponent()
        {
            AvaloniaXamlLoader.Load( this );
        }

        /// <summary>
        /// Obtiene la ventana principal, en la que está incrustada esta vista:
        /// los diálogos se abren sobre ella.
        /// </summary>
        Window Ventana => (Window) TopLevel.GetTopLevel( this )!;

        /// <summary>Obtiene el cliente seleccionado en la tabla, o null.</summary>
        Cliente? ClienteSeleccionado => this.GetControl<DataGrid>( "DtClientes" ).SelectedItem as Cliente;

        /// <summary>Da de alta un cliente nuevo.</summary>
        async void OnNuevo()
        {
            var dlg = new PersonaDlg( "Nuevo cliente", null, "", "",
                                      dni => this.clientes.All.Any( c => c.Dni == dni ) );

            await dlg.ShowDialog( this.Ventana );

            if ( dlg.Aceptado ) {
                var cliente = new Cliente( dlg.Dni, dlg.Nombre, dlg.Email );

                this.clientes.Add( cliente );
                this.ActualizaClientes( cliente );
                this.Informa( $"Cliente {cliente.Nombre} dado de alta." );
            }
        }

        /// <summary>Modifica el nombre o el email del cliente seleccionado.</summary>
        async void OnModificar()
        {
            Cliente? cliente = this.ClienteSeleccionado;

            if ( cliente is null ) {
                this.Informa( "Selecciona antes un cliente." );
                return;
            }

            var dlg = new PersonaDlg( "Modificar cliente", cliente.Dni, cliente.Nombre, cliente.Email, _ => false );
            await dlg.ShowDialog( this.Ventana );

            if ( dlg.Aceptado ) {
                // Se modifica el mismo objeto: sus reparaciones ven el cambio
                cliente.Nombre = dlg.Nombre;
                cliente.Email = dlg.Email;
                this.ActualizaClientes( cliente );
                this.Informa( $"Cliente {cliente.Nombre} modificado." );
            }
        }

        /// <summary>Elimina el cliente seleccionado, si no tiene reparaciones.</summary>
        async void OnEliminar()
        {
            Cliente? cliente = this.ClienteSeleccionado;

            if ( cliente is null ) {
                this.Informa( "Selecciona antes un cliente." );
                return;
            }

            int numReparaciones = this.ReparacionesDe( cliente ).Count;

            if ( numReparaciones > 0 ) {
                await MensajeDlg.Avisa( this.Ventana, "No se puede eliminar",
                                        $"{cliente.Nombre} tiene {numReparaciones} reparación(es): elimínalas antes." );
                return;
            }

            if ( await MensajeDlg.Pregunta( this.Ventana, "Eliminar cliente",
                                            $"¿Eliminar a {cliente.Nombre} ({cliente.Dni})?" ) )
            {
                this.clientes.Remove( cliente );
                this.ActualizaClientes( null );
                this.Informa( $"Cliente {cliente.Nombre} eliminado." );
            }
        }

        /// <summary>Crea una reparación para el cliente seleccionado.</summary>
        async void OnNuevaReparacion()
        {
            Cliente? cliente = this.ClienteSeleccionado;

            if ( cliente is null ) {
                this.Informa( "Selecciona antes un cliente." );
                return;
            }

            var dlg = new ReparacionDlg( this.clientes, this.personal, null, cliente );
            await dlg.ShowDialog( this.Ventana );

            if ( dlg.Aceptado ) {
                this.reparaciones.Alta( dlg.CreaReparacion() );
                this.ActualizaReparaciones();
                this.Informa( $"Nueva reparación para {cliente.Nombre}." );
            }
        }

        /// <summary>Vuelve a cargar la tabla de clientes, ordenados por nombre.</summary>
        /// <param name="aSeleccionar">El cliente a dejar seleccionado, o null.</param>
        void ActualizaClientes(Cliente? aSeleccionar)
        {
            var dtClientes = this.GetControl<DataGrid>( "DtClientes" );
            var resultados = new Buscador( this.clientes.All, this.personal.ListaPersonal, this.reparaciones.Todas ).BuscaClientes( this.GetControl<TextBox>( "EdTexto" ).Text ?? "",
                                                                       this.CampoElegido() );

            // El buscador devuelve siempre una lista nueva, ordenada por nombre
            // (si se asignara la misma lista, el DataGrid no se refrescaría)
            dtClientes.ItemsSource = resultados;
            dtClientes.SelectedItem = aSeleccionar;
            this.ActualizaReparaciones();
            this.Informa( $"{resultados.Count} de {this.clientes.All.Count()} cliente(s)." );
        }

        /// <summary>Muestra las reparaciones del cliente seleccionado.</summary>
        void ActualizaReparaciones()
        {
            var dtReparaciones = this.GetControl<DataGrid>( "DtReparaciones" );
            var lblReparaciones = this.GetControl<Label>( "LblReparaciones" );
            Cliente? cliente = this.ClienteSeleccionado;

            if ( cliente is null ) {
                dtReparaciones.ItemsSource = null;
                lblReparaciones.Content = "Selecciona un cliente para ver sus reparaciones";
            } else {
                var reparaciones = this.ReparacionesDe( cliente );

                dtReparaciones.ItemsSource = reparaciones;
                lblReparaciones.Content = $"Reparaciones de {cliente.Nombre}: {reparaciones.Count} "
                                        + $"({reparaciones.Count( r => r.Estado == EstadoDeLaReparacion.Pendiente )} pendientes)";
            }
        }

        /// <summary>Devuelve las reparaciones de un cliente, de la más reciente a la más antigua.</summary>
        List<Reparacion> ReparacionesDe(Cliente cliente)
        {
            return this.reparaciones.Todas
                        .Where( r => r.Cliente == cliente )
                        .OrderByDescending( r => r.FechaInicial )
                        .ToList();
        }

        /// <summary>Traduce la opción elegida en el ComboBox al campo de búsqueda.</summary>
        /// <returns>El <see cref="CampoPersona"/> elegido.</returns>
        CampoPersona CampoElegido()
        {
            CampoPersona toret;

            switch ( this.GetControl<ComboBox>( "CbCampo" ).SelectedIndex ) {
                case 1: toret = CampoPersona.Dni;
                    break;
                case 2: toret = CampoPersona.Nombre;
                    break;
                case 3: toret = CampoPersona.Email;
                    break;
                default: toret = CampoPersona.Todos;
                    break;
            }

            return toret;
        }

        /// <summary>Vacía la búsqueda y vuelve a mostrar todo.</summary>
        void OnLimpiar()
        {
            this.GetControl<TextBox>( "EdTexto" ).Text = "";
            this.GetControl<ComboBox>( "CbCampo" ).SelectedIndex = 0;
            this.ActualizaClientes( null );
        }

        /// <summary>
        /// Muestra un mensaje en la barra inferior y avisa a la ventana principal,
        /// porque los datos pueden haber cambiado.
        /// </summary>
        /// <param name="mensaje">El mensaje.</param>
        void Informa(string mensaje)
        {
            this.GetControl<Label>( "LblInfo" ).Content = mensaje;
            this.alCambiar();
        }

        /// <summary>Los clientes (parte de Clientes).</summary>
        readonly RegistroClientes clientes;

        /// <summary>El personal (parte de Personal).</summary>
        readonly ContenedorDatos personal;

        /// <summary>Las reparaciones (parte de Reparaciones).</summary>
        readonly GestorReparaciones reparaciones;

        /// <summary>Lo que hay que hacer cuando cambian los datos (actualizar el resumen).</summary>
        readonly Action alCambiar;
    }
}
