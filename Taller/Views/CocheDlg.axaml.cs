namespace TallerApp {
    using System;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Taller.Core.Coches;


    /// <summary>
    /// Diálogo para dar de alta o modificar un coche.
    /// Comprueba los datos con las reglas de <see cref="Coche"/> (parte de Coches)
    /// antes de cerrarse, así que si <see cref="Aceptado"/> es true, son válidos.
    /// </summary>
    public partial class CocheDlg: Window {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public CocheDlg()
            : this( null, _ => false )
        {
        }

        /// <summary>Crea el diálogo.</summary>
        /// <param name="coche">El coche a modificar, o null para un alta.</param>
        /// <param name="existeMatricula">Lambda que dice si una matrícula ya está dada de alta.</param>
        public CocheDlg(Coche? coche, Func<string, bool> existeMatricula)
        {
            InitializeComponent();

            this.existeMatricula = existeMatricula;
            this.matriculaOriginal = coche?.Matricula;
            this.Title = coche is null ? "Nuevo coche" : "Modificar coche";
            this.Matricula = this.Marca = this.Modelo = "";

            this.GetControl<Button>( "BtGuardar" ).Click += (_, _) => this.OnGuardar();
            this.GetControl<Button>( "BtCancelar" ).Click += (_, _) => this.Close();

            if ( coche is not null ) {
                this.GetControl<TextBox>( "EdMatricula" ).Text = coche.Matricula;
                this.GetControl<TextBox>( "EdMarca" ).Text = coche.Marca;
                this.GetControl<TextBox>( "EdModelo" ).Text = coche.Modelo;
            }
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
            string matricula = "";
            string marca = ( this.GetControl<TextBox>( "EdMarca" ).Text ?? "" ).Trim();
            string modelo = ( this.GetControl<TextBox>( "EdModelo" ).Text ?? "" ).Trim();
            string error = "";

            try {
                matricula = Coche.NormalizaMatricula( this.GetControl<TextBox>( "EdMatricula" ).Text ?? "" );
            } catch(ArgumentException) {
                error = "Matrícula no válida: 1234BCD (sin vocales) o provincial, como PO1234AB.";
            }

            if ( error.Length == 0
              && matricula != this.matriculaOriginal
              && this.existeMatricula( matricula ) )
            {
                error = $"Ya existe un coche con la matrícula {matricula}.";
            }
            else
            if ( error.Length == 0
              && ( marca.Length == 0 || modelo.Length == 0 ) )
            {
                error = "La marca y el modelo no pueden estar vacíos.";
            }

            this.GetControl<TextBlock>( "TbError" ).Text = error;

            if ( error.Length == 0 ) {
                this.Matricula = matricula;
                this.Marca = marca;
                this.Modelo = modelo;
                this.Aceptado = true;
                this.Close();
            }
        }

        /// <summary>Obtiene si el usuario guardó (con datos válidos).</summary>
        public bool Aceptado { get; private set; }

        /// <summary>Obtiene la matrícula introducida, normalizada.</summary>
        public string Matricula { get; private set; }

        /// <summary>Obtiene la marca introducida.</summary>
        public string Marca { get; private set; }

        /// <summary>Obtiene el modelo introducido.</summary>
        public string Modelo { get; private set; }

        /// <summary>La matrícula del coche que se modifica, o null en un alta.</summary>
        readonly string? matriculaOriginal;

        /// <summary>Dice si una matrícula ya está dada de alta.</summary>
        readonly Func<string, bool> existeMatricula;
    }
}
