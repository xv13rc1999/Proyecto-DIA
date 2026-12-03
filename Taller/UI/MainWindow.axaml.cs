namespace Taller.UI {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Xml;
    using System.Xml.Linq;
    using System.Xml.Serialization;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Core;
    using Core.Coches;
    using Proyecto.Core.Models;
    using Proyecto.Core.Services;
    using Utils.DTOs;


    /// <summary>
    /// Ventana principal. Como en el GUI2 del ejemplo ProjectManagement:
    /// crea una única vez las clases de cada parte de la fase 1 y se las pasa
    /// a las ventanas, así que lo que se da de alta en una se ve en todas las demás.
    /// Todos los datos se guardan en un único XML.
    /// </summary>
    public partial class MainWindow: Window {
        /// <summary>Crea la ventana principal y carga los datos.</summary>
        public MainWindow()
        {
            InitializeComponent();

            this.CargaDatos();

            var opGuardar = this.GetControl<MenuItem>( "OpGuardar" );
            var opSalir = this.GetControl<MenuItem>( "OpSalir" );

            opGuardar.Click += (_, _) => this.OnGuardar();
            opSalir.Click += (_, _) => this.Close();

            // Cada acción se enlaza a la vez con su opción de menú y con su botón
            this.Enlaza( "OpClientes", "BtClientes",
                         () => this.Abre( new ClientesWindow( this.clientes, this.personal, this.reparaciones ) ) );
            this.Enlaza( "OpCoches", "BtCoches",
                         () => this.Abre( new CochesWindow( this.coches ) ) );
            this.Enlaza( "OpPersonal", "BtPersonal",
                         () => this.Abre( new PersonalWindow( this.clientes, this.personal, this.reparaciones ) ) );
            this.Enlaza( "OpReparaciones", "BtReparaciones",
                         () => this.Abre( new ReparacionesWindow( this.clientes, this.personal, this.reparaciones ) ) );
            this.Enlaza( "OpEstadisticas", "BtEstadisticas",
                         () => this.Abre( new EstadisticasWindow( this.reparaciones ) ) );

            // Al cerrar la aplicación, se guarda automáticamente
            this.Closing += (_, _) => this.OnCerrando();

            this.ActualizaResumen();
        }

        /// <summary>Carga el XAML y centra la ventana en la pantalla.</summary>
        void InitializeComponent()
        {
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            AvaloniaXamlLoader.Load( this );
        }

        /// <summary>Hace que una opción de menú y un botón ejecuten la misma acción.</summary>
        /// <param name="nombreOpcion">El Name del MenuItem.</param>
        /// <param name="nombreBoton">El Name del Button.</param>
        /// <param name="accion">Lo que hay que hacer.</param>
        void Enlaza(string nombreOpcion, string nombreBoton, Action accion)
        {
            this.GetControl<MenuItem>( nombreOpcion ).Click += (_, _) => accion();
            this.GetControl<Button>( nombreBoton ).Click += (_, _) => accion();
        }

        /// <summary>
        /// Abre una ventana como diálogo y, al cerrarse, actualiza el resumen
        /// (puede haber altas o bajas).
        /// </summary>
        /// <param name="ventana">La ventana a abrir.</param>
        async void Abre(Window ventana)
        {
            await ventana.ShowDialog( this );
            this.ActualizaResumen();
        }

        /// <summary>
        /// Carga los datos de taller.xml. Si no existe, empieza sin datos.
        /// Si existe pero no se puede leer, empieza sin datos
        /// y NO guarda al salir, para no sobrescribir el archivo dañado.
        /// </summary>
        void CargaDatos()
        {
            var listaPersonal = new List<Personal>();
            var listaReparaciones = new List<Reparacion>();

            this.guardarAlSalir = true;
            this.aviso = "";

            if ( File.Exists( ArchivoDatos ) ) {
                try {
                    XElement raiz = XElement.Load( ArchivoDatos );

                    // Cada parte se lee con su propio mecanismo
                    this.clientes = RegistroClientes.FromXml( raiz.Element( "Clientes" ) ?? new XElement( "Clientes" ) );
                    this.coches.Recupera( raiz.Element( "coches" ) ?? new XElement( "coches" ) );
                    listaPersonal = Deserializa<List<PersonalAsignadoDTO>>( raiz.Element( EtqPersonal ) )
                                        .Select( dto => new Personal( dto.Dni, dto.Nombre, dto.Email ) )
                                        .ToList();
                    listaReparaciones = Deserializa<List<Reparacion>>( raiz.Element( EtqReparaciones ) );

                    // Las reparaciones guardan DNIs: se enlazan con el cliente y el trabajador reales
                    foreach(Reparacion r in listaReparaciones) {
                        r.Cliente = this.clientes.All.FirstOrDefault( c => c.Dni == r.DniCliente )
                                        ?? throw new XmlException( $"XML: reparación {r.Id} con cliente inexistente" );
                        r.TrabajadorEncargado = listaPersonal.FirstOrDefault( p => p.Dni == r.DniTrabajador );
                    }
                } catch(Exception) {
                    this.clientes = new RegistroClientes();
                    this.coches = new GestorCoches();
                    listaPersonal = new List<Personal>();
                    listaReparaciones = new List<Reparacion>();
                    this.guardarAlSalir = false;
                    this.aviso = "No se han podido leer los datos guardados. "
                               + "Los cambios de esta sesión no se guardarán.";
                }
            }

            // Personal y Reparaciones comparten la misma lista de reparaciones
            this.personal = new ContenedorDatos( listaPersonal, listaReparaciones, new List<Cliente>() );
            this.reparaciones = new GestorReparaciones( listaReparaciones );
        }

        /// <summary>Guarda todos los datos en el XML único, cada parte con su propio mecanismo.</summary>
        void GuardaDatos()
        {
            var personal = this.personal.ListaPersonal
                                .Select( p => new PersonalAsignadoDTO { Dni = p.Dni, Nombre = p.Nombre, Email = p.Email } )
                                .ToList();

            new XElement( "Taller",
                    this.clientes.ToXml(),
                    new XElement( EtqPersonal, Serializa( personal ) ),
                    this.coches.ToXml(),
                    new XElement( EtqReparaciones, Serializa( this.reparaciones.Todas.ToList() ) ) )
                .Save( ArchivoDatos );
        }

        /// <summary>Convierte un objeto a XML con XmlSerializer (como hacen Personal y Reparaciones).</summary>
        static XElement Serializa<T>(T objeto)
        {
            var doc = new XDocument();

            using (XmlWriter escritor = doc.CreateWriter()) {
                new XmlSerializer( typeof( T ) ).Serialize( escritor, objeto );
            }

            return doc.Root!;
        }

        /// <summary>Recupera un objeto guardado con <see cref="Serializa"/>. Si la sección no existe, devuelve uno vacío.</summary>
        static T Deserializa<T>(XElement? seccion) where T: new()
        {
            XElement? contenido = seccion?.Elements().FirstOrDefault();

            if ( contenido is null ) {
                return new T();
            }

            using (XmlReader lector = contenido.CreateReader()) {
                return (T) ( new XmlSerializer( typeof( T ) ).Deserialize( lector )
                                ?? throw new XmlException( $"XML: no se pudo leer {seccion!.Name}" ) );
            }
        }

        /// <summary>Guarda los datos (opción de menú Archivo > Guardar).</summary>
        void OnGuardar()
        {
            try {
                this.GuardaDatos();
                this.guardarAlSalir = true;
                this.aviso = "Datos guardados.";
            } catch(IOException exc) {
                this.aviso = "Error al guardar: " + exc.Message;
            }

            this.ActualizaResumen();
        }

        /// <summary>Guarda los datos al cerrar, salvo que la carga hubiera fallado.</summary>
        void OnCerrando()
        {
            if ( this.guardarAlSalir ) {
                this.GuardaDatos();
            }
        }

        /// <summary>Muestra en la barra inferior cuántos elementos hay y el último aviso.</summary>
        void ActualizaResumen()
        {
            var lblResumen = this.GetControl<Label>( "LblResumen" );

            lblResumen.Content = Cuenta( this.clientes.All.Count(), "cliente", "clientes" ) + ", "
                               + Cuenta( this.coches.Count, "coche", "coches" ) + ", "
                               + Cuenta( this.personal.ListaPersonal.Count, "empleado", "empleados" ) + ", "
                               + Cuenta( this.reparaciones.Todas.Count(), "reparación", "reparaciones" )
                               + ( this.aviso.Length > 0 ? "\n" + this.aviso : "" );
        }

        /// <summary>Escribe una cantidad con su palabra en singular o en plural.</summary>
        static string Cuenta(int n, string singular, string plural)
        {
            return $"{n} {( n == 1 ? singular : plural )}";
        }

        /// <summary>Nombre del archivo con todos los datos.</summary>
        const string ArchivoDatos = "taller.xml";

        /// <summary>Elementos XML que agrupan las partes guardadas con XmlSerializer.</summary>
        const string EtqPersonal = "Personal";
        const string EtqReparaciones = "Reparaciones";

        /// <summary>Los clientes (parte de Clientes).</summary>
        RegistroClientes clientes = new RegistroClientes();

        /// <summary>Los coches (parte de Coches).</summary>
        GestorCoches coches = new GestorCoches();

        /// <summary>El personal (parte de Personal).</summary>
        ContenedorDatos personal = new ContenedorDatos();

        /// <summary>Las reparaciones (parte de Reparaciones).</summary>
        GestorReparaciones reparaciones = new GestorReparaciones( new List<Reparacion>() );

        /// <summary>Si hay que guardar al salir.</summary>
        bool guardarAlSalir;

        /// <summary>El último aviso para el usuario (carga, guardado...).</summary>
        string aviso = "";
    }
}
