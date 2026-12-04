namespace TallerApp {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Taller.Core;
    using Taller.Core.Busquedas;
    using Taller.Utils;
    using Proyecto.Core.Models;
    using Proyecto.Core.Services;
    using EstadoDeLaReparacion = Proyecto.Core.Models.Enum.EstadoReparacion;


    /// <summary>
    /// Gestión de personal: altas, bajas y modificaciones, con la búsqueda
    /// integrada encima de la tabla (parte de Búsquedas).
    /// Las operaciones las hace <see cref="ContenedorDatos"/> (parte de Personal).
    /// Al seleccionar un empleado se ven sus reparaciones asignadas (sus tickets),
    /// que es la consulta que pide el enunciado.
    /// </summary>
    public partial class VistaPersonal: UserControl {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public VistaPersonal()
            : this( new RegistroClientes(), new ContenedorDatos(), new GestorReparaciones( new List<Reparacion>() ), () => { } )
        {
        }

        /// <summary>Crea la vista sobre los datos de las partes de la fase 1.</summary>
        /// <param name="clientes">Los clientes (parte de Clientes).</param>
        /// <param name="personal">El personal (parte de Personal).</param>
        /// <param name="reparaciones">Las reparaciones (parte de Reparaciones).</param>
        /// <param name="alCambiar">Lo que hay que hacer cuando cambian los datos.</param>
        public VistaPersonal(RegistroClientes clientes, ContenedorDatos personal, GestorReparaciones reparaciones, Action alCambiar)
        {
            InitializeComponent();

            this.alCambiar = alCambiar;
            this.clientes = clientes;
            this.personal = personal;
            this.reparaciones = reparaciones;

            // Búsqueda en vivo (parte de Búsquedas): filtra la misma tabla en la que se gestiona
            this.GetControl<TextBox>( "EdTexto" ).KeyUp += (_, _) => this.ActualizaPersonal( null );
            this.GetControl<ComboBox>( "CbCampo" ).SelectionChanged += (_, _) => this.ActualizaPersonal( null );
            this.GetControl<Button>( "BtLimpiar" ).Click += (_, _) => this.OnLimpiar();

            var dtPersonal = this.GetControl<DataGrid>( "DtPersonal" );

            this.GetControl<Button>( "BtNuevo" ).Click += (_, _) => this.OnNuevo();
            this.GetControl<Button>( "BtModificar" ).Click += (_, _) => this.OnModificar();
            this.GetControl<Button>( "BtEliminar" ).Click += (_, _) => this.OnEliminar();

            dtPersonal.SelectionChanged += (_, _) => this.ActualizaReparaciones();
            dtPersonal.DoubleTapped += (_, _) => this.OnModificar();

            this.ActualizaPersonal( null );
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

        /// <summary>Obtiene el empleado seleccionado en la tabla, o null.</summary>
        Personal? EmpleadoSeleccionado => this.GetControl<DataGrid>( "DtPersonal" ).SelectedItem as Personal;

        /// <summary>Da de alta un empleado nuevo.</summary>
        async void OnNuevo()
        {
            var dlg = new PersonaDlg( "Nuevo empleado", null, "", "",
                                      dni => this.personal.ListaPersonal.Any( p => p.Dni == dni ) );

            await dlg.ShowDialog( this.Ventana );

            if ( dlg.Aceptado ) {
                CodigoValidacion codigo = this.personal.AñadirPersonal( dlg.Dni, dlg.Nombre, dlg.Email );

                if ( codigo == CodigoValidacion.Ok ) {
                    var empleado = this.personal.ListaPersonal.First( p => p.Dni == dlg.Dni );

                    this.ActualizaPersonal( empleado );
                    this.Informa( $"Empleado {empleado.Nombre} dado de alta." );
                } else {
                    await MensajeDlg.Avisa( this.Ventana, "No se puede dar de alta", Explica( codigo ) );
                }
            }
        }

        /// <summary>Modifica el nombre o el email del empleado seleccionado.</summary>
        async void OnModificar()
        {
            Personal? empleado = this.EmpleadoSeleccionado;

            if ( empleado is null ) {
                this.Informa( "Selecciona antes un empleado." );
                return;
            }

            var dlg = new PersonaDlg( "Modificar empleado", empleado.Dni, empleado.Nombre, empleado.Email, _ => false );
            await dlg.ShowDialog( this.Ventana );

            if ( dlg.Aceptado ) {
                CodigoValidacion codigo = this.personal.ActualizarPersonal( empleado.Dni, dlg.Nombre, dlg.Email );

                if ( codigo == CodigoValidacion.Ok ) {
                    this.ActualizaPersonal( empleado );
                    this.Informa( $"Empleado {empleado.Nombre} modificado." );
                }
                else
                if ( codigo != CodigoValidacion.PersonalModificationSameValues ) {
                    await MensajeDlg.Avisa( this.Ventana, "No se puede modificar", Explica( codigo ) );
                }
            }
        }

        /// <summary>
        /// Elimina el empleado seleccionado. Sus reparaciones quedan
        /// sin trabajador asignado (así lo hace ContenedorDatos).
        /// </summary>
        async void OnEliminar()
        {
            Personal? empleado = this.EmpleadoSeleccionado;

            if ( empleado is null ) {
                this.Informa( "Selecciona antes un empleado." );
                return;
            }

            int numReparaciones = this.ReparacionesDe( empleado ).Count;
            string aviso = numReparaciones == 0 ? ""
                         : $"\nSus {numReparaciones} reparación(es) quedarán sin trabajador asignado.";

            if ( await MensajeDlg.Pregunta( this.Ventana, "Eliminar empleado",
                                            $"¿Eliminar a {empleado.Nombre} ({empleado.Dni})?{aviso}" ) )
            {
                CodigoValidacion codigo = this.personal.EliminarPersonal( empleado.Dni );

                if ( codigo == CodigoValidacion.Ok ) {
                    this.ActualizaPersonal( null );
                    this.Informa( $"Empleado {empleado.Nombre} eliminado." );
                } else {
                    await MensajeDlg.Avisa( this.Ventana, "No se puede eliminar", Explica( codigo ) );
                }
            }
        }

        /// <summary>Vuelve a cargar la tabla con el personal que cumple la búsqueda.</summary>
        /// <param name="aSeleccionar">El empleado a dejar seleccionado, o null.</param>
        void ActualizaPersonal(Personal? aSeleccionar)
        {
            var dtPersonal = this.GetControl<DataGrid>( "DtPersonal" );
            var resultados = new Buscador( this.clientes.All, this.personal.ListaPersonal, this.reparaciones.Todas ).BuscaEmpleados( this.GetControl<TextBox>( "EdTexto" ).Text ?? "",
                                                                        this.CampoElegido() );

            // El buscador devuelve siempre una lista nueva, ordenada por nombre
            // (si se asignara la misma lista, el DataGrid no se refrescaría)
            dtPersonal.ItemsSource = resultados;
            dtPersonal.SelectedItem = aSeleccionar;
            this.ActualizaReparaciones();
            this.Informa( $"{resultados.Count} de {this.personal.ListaPersonal.Count} empleado(s)." );
        }

        /// <summary>Muestra las reparaciones asignadas (tickets) del empleado seleccionado.</summary>
        void ActualizaReparaciones()
        {
            var dtReparaciones = this.GetControl<DataGrid>( "DtReparaciones" );
            var lblReparaciones = this.GetControl<Label>( "LblReparaciones" );
            Personal? empleado = this.EmpleadoSeleccionado;

            if ( empleado is null ) {
                dtReparaciones.ItemsSource = null;
                lblReparaciones.Content = "Selecciona un empleado para ver sus reparaciones asignadas";
            } else {
                var reparaciones = this.ReparacionesDe( empleado );

                dtReparaciones.ItemsSource = reparaciones;
                lblReparaciones.Content = $"Tickets asignados a {empleado.Nombre}: {reparaciones.Count} "
                                        + $"({reparaciones.Count( r => r.Estado == EstadoDeLaReparacion.Pendiente )} pendientes)";
            }
        }

        /// <summary>Devuelve las reparaciones de un empleado, de la más reciente a la más antigua.</summary>
        List<Reparacion> ReparacionesDe(Personal personal)
        {
            return this.reparaciones.Todas
                        .Where( r => r.TrabajadorEncargado == personal )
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
            this.ActualizaPersonal( null );
        }

        /// <summary>Traduce un código de ContenedorDatos a un mensaje para el usuario.</summary>
        /// <param name="codigo">El código devuelto.</param>
        /// <returns>El mensaje.</returns>
        static string Explica(CodigoValidacion codigo)
        {
            string toret;

            switch ( codigo ) {
                case CodigoValidacion.DniInvalidLength:
                case CodigoValidacion.DniInvalidFormat:
                case CodigoValidacion.DniInvalidLetter:
                    toret = "El DNI no es válido.";
                    break;
                case CodigoValidacion.DniDuplicated:
                    toret = "Ya existe un empleado con ese DNI.";
                    break;
                case CodigoValidacion.EmailDuplicated:
                    toret = "Ya existe un empleado con ese e-mail.";
                    break;
                case CodigoValidacion.NombreEmpty:
                    toret = "El nombre no puede estar vacío.";
                    break;
                case CodigoValidacion.EmailEmpty:
                case CodigoValidacion.EmailInvalidFormat:
                    toret = "El e-mail no es válido.";
                    break;
                case CodigoValidacion.PersonalNotFound:
                    toret = "Ese empleado ya no existe.";
                    break;
                default:
                    toret = $"No se pudo completar la operación ({codigo}).";
                    break;
            }

            return toret;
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
