namespace TallerApp {
    using System;
    using Avalonia.Controls;
    using Avalonia.Markup.Xaml;

    using Taller.Utils;


    /// <summary>
    /// Diálogo para dar de alta o modificar una persona (cliente o empleado).
    /// Se comparte porque ambos tienen los mismos datos: DNI, nombre y email.
    /// Comprueba los datos con <see cref="ValidadorComun"/> (parte de Personal)
    /// antes de cerrarse, así que si <see cref="Aceptado"/> es true, son válidos.
    /// </summary>
    public partial class PersonaDlg: Window {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public PersonaDlg()
            : this( "Persona", null, "", "", _ => false )
        {
        }

        /// <summary>Crea el diálogo.</summary>
        /// <param name="titulo">El título, p.ej. "Nuevo cliente".</param>
        /// <param name="dni">El DNI de la persona a modificar, o null para un alta.</param>
        /// <param name="nombre">El nombre actual (en una modificación).</param>
        /// <param name="email">El email actual (en una modificación).</param>
        /// <param name="existeDni">
        /// Lambda que dice si un DNI ya está dado de alta; solo se usa en las altas.
        /// </param>
        public PersonaDlg(string titulo, string? dni, string nombre, string email, Func<string, bool> existeDni)
        {
            InitializeComponent();

            this.Title = titulo;
            this.existeDni = existeDni;
            this.esAlta = dni is null;
            this.Dni = this.Nombre = this.Email = "";

            this.GetControl<Button>( "BtGuardar" ).Click += (_, _) => this.OnGuardar();
            this.GetControl<Button>( "BtCancelar" ).Click += (_, _) => this.Close();

            if ( dni is not null ) {
                var edDni = this.GetControl<TextBox>( "EdDni" );

                // El DNI identifica a la persona: en una modificación no se puede cambiar
                edDni.Text = dni;
                edDni.IsReadOnly = true;
                this.GetControl<TextBox>( "EdNombre" ).Text = nombre;
                this.GetControl<TextBox>( "EdEmail" ).Text = email;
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
            string dni = ( this.GetControl<TextBox>( "EdDni" ).Text ?? "" ).Replace( " ", "" ).Replace( "-", "" ).ToUpper();
            string nombre = ( this.GetControl<TextBox>( "EdNombre" ).Text ?? "" ).Trim();
            string email = ( this.GetControl<TextBox>( "EdEmail" ).Text ?? "" ).Trim();
            string error = "";

            if ( ValidadorComun.ComprobarDni( dni ) != CodigoValidacion.Ok ) {
                error = "El DNI debe tener 8 cifras y la letra correcta.";
            }
            else
            if ( this.esAlta && this.existeDni( dni ) ) {
                error = $"Ya existe alguien con el DNI {dni}.";
            }
            else
            if ( ValidadorComun.ComprobarNombre( nombre ) != CodigoValidacion.Ok ) {
                error = "El nombre no puede estar vacío.";
            }
            else
            if ( ValidadorComun.ComprobarEmail( email ) != CodigoValidacion.Ok ) {
                error = "El e-mail debe tener el formato nombre@dominio.ext";
            }

            this.GetControl<TextBlock>( "TbError" ).Text = error;

            if ( error.Length == 0 ) {
                this.Dni = dni;
                this.Nombre = nombre;
                this.Email = email;
                this.Aceptado = true;
                this.Close();
            }
        }

        /// <summary>Obtiene si el usuario guardó (con datos válidos).</summary>
        public bool Aceptado { get; private set; }

        /// <summary>Obtiene el DNI introducido, en mayúsculas y sin espacios.</summary>
        public string Dni { get; private set; }

        /// <summary>Obtiene el nombre introducido.</summary>
        public string Nombre { get; private set; }

        /// <summary>Obtiene el e-mail introducido.</summary>
        public string Email { get; private set; }

        /// <summary>Si es un alta (true) o una modificación (false).</summary>
        readonly bool esAlta;

        /// <summary>Dice si un DNI ya está dado de alta.</summary>
        readonly Func<string, bool> existeDni;
    }
}
