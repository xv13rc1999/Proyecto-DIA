namespace TallerApp {
    using System.Threading.Tasks;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;


    /// <summary>
    /// Ventana de mensaje, construida solo con código (sin XAML).
    /// Basada en el MessageBox del proyecto DemoAvalonia del profesor,
    /// con la opción de pedir confirmación (Sí / No).
    /// </summary>
    public class MensajeDlg: Window {
        /// <summary>Constructor sin parámetros, exigido por Avalonia.</summary>
        public MensajeDlg()
            : this( "Taller", "", false )
        {
        }

        /// <summary>Crea la ventana de mensaje.</summary>
        /// <param name="titulo">El título de la ventana.</param>
        /// <param name="mensaje">El texto a mostrar.</param>
        /// <param name="pideConfirmacion">true: botones Sí y No; false: solo Aceptar.</param>
        public MensajeDlg(string titulo, string mensaje, bool pideConfirmacion)
        {
            this.Title = titulo;
            this.MinWidth = 320;
            this.MaxWidth = 600;
            this.CanResize = false;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var pnlPrincipal = new DockPanel { Margin = new Thickness( 10 ) };
            var pnlBotones = new StackPanel {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness( 5 )
            };
            var tbMensaje = new TextBlock {
                Text = mensaje,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness( 10 )
            };

            if ( pideConfirmacion ) {
                var btNo = new Button { Content = "No", Margin = new Thickness( 5 ) };
                var btSi = new Button { Content = "Sí", Margin = new Thickness( 5 ) };

                btNo.Click += (_, _) => this.Close();
                btSi.Click += (_, _) => { this.Confirmado = true; this.Close(); };
                pnlBotones.Children.Add( btNo );
                pnlBotones.Children.Add( btSi );
            } else {
                var btAceptar = new Button { Content = "Aceptar", Margin = new Thickness( 5 ) };

                btAceptar.Click += (_, _) => this.Close();
                pnlBotones.Children.Add( btAceptar );
            }

            DockPanel.SetDock( pnlBotones, Dock.Bottom );
            pnlPrincipal.Children.Add( pnlBotones );
            pnlPrincipal.Children.Add( tbMensaje );
            this.Content = pnlPrincipal;
        }

        /// <summary>Obtiene si el usuario pulsó "Sí".</summary>
        public bool Confirmado { get; private set; }

        /// <summary>Muestra un aviso y espera a que se cierre.</summary>
        /// <param name="owner">La ventana desde la que se abre.</param>
        /// <param name="titulo">El título.</param>
        /// <param name="mensaje">El texto.</param>
        public static async Task Avisa(Window owner, string titulo, string mensaje)
        {
            await new MensajeDlg( titulo, mensaje, false ).ShowDialog( owner );
        }

        /// <summary>Hace una pregunta de sí o no.</summary>
        /// <param name="owner">La ventana desde la que se abre.</param>
        /// <param name="titulo">El título.</param>
        /// <param name="pregunta">El texto de la pregunta.</param>
        /// <returns>true si el usuario pulsó "Sí".</returns>
        public static async Task<bool> Pregunta(Window owner, string titulo, string pregunta)
        {
            var dlg = new MensajeDlg( titulo, pregunta, true );

            await dlg.ShowDialog( owner );
            return dlg.Confirmado;
        }
    }
}
