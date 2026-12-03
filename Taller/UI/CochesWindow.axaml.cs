namespace Taller.UI {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Core;
    using Core.Coches;


    /// <summary>
    /// Gestión de coches: altas, bajas y modificaciones, con un filtro en vivo.
    /// Las operaciones y el filtro los hace <see cref="GestorCoches"/> (parte de Coches).
    /// </summary>
    public partial class CochesWindow: Window {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public CochesWindow()
            : this( new GestorCoches() )
        {
        }

        /// <summary>Crea la ventana sobre los coches.</summary>
        /// <param name="coches">Los coches (parte de Coches).</param>
        public CochesWindow(GestorCoches coches)
        {
            InitializeComponent();

            this.coches = coches;

            this.GetControl<MenuItem>( "OpNuevo" ).Click += (_, _) => this.OnNuevo();
            this.GetControl<MenuItem>( "OpModificar" ).Click += (_, _) => this.OnModificar();
            this.GetControl<MenuItem>( "OpEliminar" ).Click += (_, _) => this.OnEliminar();
            this.GetControl<MenuItem>( "OpCerrar" ).Click += (_, _) => this.Close();
            this.GetControl<Button>( "BtNuevo" ).Click += (_, _) => this.OnNuevo();
            this.GetControl<Button>( "BtModificar" ).Click += (_, _) => this.OnModificar();
            this.GetControl<Button>( "BtEliminar" ).Click += (_, _) => this.OnEliminar();
            this.GetControl<TextBox>( "EdFiltro" ).KeyUp += (_, _) => this.ActualizaCoches( null );
            this.GetControl<DataGrid>( "DtCoches" ).DoubleTapped += (_, _) => this.OnModificar();

            this.ActualizaCoches( null );
        }

        /// <summary>Carga el XAML y centra la ventana sobre la principal.</summary>
        void InitializeComponent()
        {
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            AvaloniaXamlLoader.Load( this );
        }

        /// <summary>Obtiene el coche seleccionado en la tabla, o null.</summary>
        Coche? CocheSeleccionado => this.GetControl<DataGrid>( "DtCoches" ).SelectedItem as Coche;

        /// <summary>Da de alta un coche nuevo.</summary>
        async void OnNuevo()
        {
            var dlg = new CocheDlg( null, mat => this.coches.Contiene( mat ) );

            await dlg.ShowDialog( this );

            if ( dlg.Aceptado ) {
                try {
                    Coche coche = this.coches.Inserta( dlg.Matricula, dlg.Marca, dlg.Modelo );

                    this.ActualizaCoches( coche );
                    this.Informa( $"Coche {coche.Matricula} dado de alta." );
                } catch(Exception exc) when ( exc is ArgumentException || exc is InvalidOperationException ) {
                    await MensajeDlg.Avisa( this, "No se puede dar de alta", exc.Message );
                }
            }
        }

        /// <summary>Modifica la matrícula, la marca o el modelo del coche seleccionado.</summary>
        async void OnModificar()
        {
            Coche? coche = this.CocheSeleccionado;

            if ( coche is null ) {
                this.Informa( "Selecciona antes un coche." );
                return;
            }

            var dlg = new CocheDlg( coche, mat => this.coches.Contiene( mat ) );
            await dlg.ShowDialog( this );

            if ( dlg.Aceptado ) {
                try {
                    this.coches.Modifica( coche.Matricula, dlg.Matricula, dlg.Marca, dlg.Modelo );
                    this.ActualizaCoches( coche );
                    this.Informa( $"Coche {coche.Matricula} modificado." );
                } catch(Exception exc) when ( exc is ArgumentException || exc is InvalidOperationException ) {
                    await MensajeDlg.Avisa( this, "No se puede modificar", exc.Message );
                }
            }
        }

        /// <summary>Elimina el coche seleccionado.</summary>
        async void OnEliminar()
        {
            Coche? coche = this.CocheSeleccionado;

            if ( coche is null ) {
                this.Informa( "Selecciona antes un coche." );
                return;
            }

            if ( await MensajeDlg.Pregunta( this, "Eliminar coche", $"¿Eliminar el coche {coche}?" ) ) {
                this.coches.Elimina( coche.Matricula );
                this.ActualizaCoches( null );
                this.Informa( $"Coche {coche.Matricula} eliminado." );
            }
        }

        /// <summary>
        /// Vuelve a cargar la tabla con los coches que cumplen el filtro,
        /// ordenados por matrícula. Un filtro vacío muestra todos.
        /// </summary>
        /// <param name="aSeleccionar">El coche a dejar seleccionado, o null.</param>
        void ActualizaCoches(Coche? aSeleccionar)
        {
            var dtCoches = this.GetControl<DataGrid>( "DtCoches" );
            List<Coche> coches = this.coches
                                    .Filtra( this.GetControl<TextBox>( "EdFiltro" ).Text ?? "" )
                                    .OrderBy( c => c.Matricula )
                                    .ToList();

            dtCoches.ItemsSource = coches;
            dtCoches.SelectedItem = aSeleccionar;
            this.Informa( $"{coches.Count} de {this.coches.Count} coche(s)." );
        }

        /// <summary>Muestra un mensaje en la barra inferior.</summary>
        /// <param name="mensaje">El mensaje.</param>
        void Informa(string mensaje)
        {
            this.GetControl<Label>( "LblInfo" ).Content = mensaje;
        }

        /// <summary>Los coches (parte de Coches).</summary>
        readonly GestorCoches coches;
    }
}
