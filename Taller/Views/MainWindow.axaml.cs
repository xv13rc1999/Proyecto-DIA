using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Taller.Core;
using Taller.Core.Coches;
using Taller.Utils.DTOs;
using Proyecto.Core.Models;
using Proyecto.Core.Services;

namespace TallerApp;

/// <summary>
/// Ventana principal: menú lateral y, a la derecha, la vista elegida.
/// Crea una única vez las clases de cada parte de la fase 1 y se las pasa
/// a las vistas, así que lo que se da de alta en una se ve en todas las demás.
/// Todos los datos se guardan en un único XML.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        this.CargaDatos();

        // Botón del menú
        var btnToggle = this.GetControl<Button>("BtnToggle");
        var menuLateral = this.GetControl<SplitView>("MenuLateral");
        btnToggle.Click += (_, _) => menuLateral.IsPaneOpen = !menuLateral.IsPaneOpen;

        // Navegación
        this.GetControl<Button>("BtnClientes").Click += (_, _) => CambiarVista(new VistaClientes(this.clientes, this.personal, this.reparaciones, this.ActualizaResumen));
        this.GetControl<Button>("BtnCoches").Click += (_, _) => CambiarVista(new VistaCoches(this.coches, this.ActualizaResumen));
        this.GetControl<Button>("BtnPersonal").Click += (_, _) => CambiarVista(new VistaPersonal(this.clientes, this.personal, this.reparaciones, this.ActualizaResumen));
        this.GetControl<Button>("BtnReparaciones").Click += (_, _) => CambiarVista(new VistaReparaciones(this.clientes, this.personal, this.reparaciones, this.ActualizaResumen));
        this.GetControl<Button>("BtnGraficos").Click += (_, _) => CambiarVista(new Estadisticas(this.reparaciones));

        // Al cambiar el tamaño de la ventana, la vista se ajusta al nuevo alto
        this.GetControl<ScrollViewer>("ScrollContenido").SizeChanged += (_, _) => AjustaAltura();

        // Guardar: con el botón y, automáticamente, al cerrar
        this.GetControl<Button>("BtnGuardar").Click += (_, _) => this.OnGuardar();
        this.Closing += (_, _) => this.OnCerrando();

        // Vista por defecto al abrir
        CambiarVista(new Estadisticas(this.reparaciones));
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void CambiarVista(UserControl nuevaVista)
    {
        var areaContenido = this.GetControl<ContentControl>("AreaContenido");
        areaContenido.Content = nuevaVista;
        AjustaAltura();

        this.ActualizaResumen();
    }

    /// <summary>
    /// Ajusta la altura de la vista: ocupa todo el alto disponible,
    /// pero nunca menos que su altura mínima (MinHeight). Si no cabe,
    /// el ScrollViewer muestra la barra de desplazamiento.
    /// </summary>
    private void AjustaAltura()
    {
        var scroll = this.GetControl<ScrollViewer>("ScrollContenido");
        var areaContenido = this.GetControl<ContentControl>("AreaContenido");
        double minimo = (areaContenido.Content as Control)?.MinHeight ?? 0;
        double disponible = scroll.Bounds.Height - areaContenido.Margin.Top - areaContenido.Margin.Bottom;

        // Al arrancar aún no tiene tamaño: se ajustará cuando lo tenga (SizeChanged)
        if (scroll.Bounds.Height <= 0)
        {
            return;
        }

        areaContenido.Height = Math.Max(minimo, Math.Max(disponible, 0));
    }

    /// <summary>
    /// Carga los datos de taller.xml. Si no existe, empieza sin datos.
    /// Si existe pero no se puede leer, empieza sin datos
    /// y NO guarda al salir, para no sobrescribir el archivo dañado.
    /// </summary>
    private void CargaDatos()
    {
        var listaPersonal = new List<Personal>();
        var listaReparaciones = new List<Reparacion>();

        this.guardarAlSalir = true;
        this.aviso = "";

        if (File.Exists(ArchivoDatos))
        {
            try
            {
                XElement raiz = XElement.Load(ArchivoDatos);

                // Cada parte se lee con su propio mecanismo
                this.clientes = RegistroClientes.FromXml(raiz.Element("Clientes") ?? new XElement("Clientes"));
                this.coches.Recupera(raiz.Element("coches") ?? new XElement("coches"));
                listaPersonal = Deserializa<List<PersonalAsignadoDTO>>(raiz.Element(EtqPersonal))
                                    .Select(dto => new Personal(dto.Dni, dto.Nombre, dto.Email))
                                    .ToList();
                listaReparaciones = Deserializa<List<Reparacion>>(raiz.Element(EtqReparaciones));

                // Las reparaciones guardan DNIs: se enlazan con el cliente y el trabajador reales
                foreach (Reparacion r in listaReparaciones)
                {
                    r.Cliente = this.clientes.All.FirstOrDefault(c => c.Dni == r.DniCliente)
                                    ?? throw new XmlException($"XML: reparación {r.Id} con cliente inexistente");
                    r.TrabajadorEncargado = listaPersonal.FirstOrDefault(p => p.Dni == r.DniTrabajador);
                }
            }
            catch (Exception)
            {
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
        this.personal = new ContenedorDatos(listaPersonal, listaReparaciones, new List<Cliente>());
        this.reparaciones = new GestorReparaciones(listaReparaciones);
    }

    /// <summary>Guarda todos los datos en el XML único, cada parte con su propio mecanismo.</summary>
    private void GuardaDatos()
    {
        var personal = this.personal.ListaPersonal
                            .Select(p => new PersonalAsignadoDTO { Dni = p.Dni, Nombre = p.Nombre, Email = p.Email })
                            .ToList();

        new XElement("Taller",
                this.clientes.ToXml(),
                new XElement(EtqPersonal, Serializa(personal)),
                this.coches.ToXml(),
                new XElement(EtqReparaciones, Serializa(this.reparaciones.Todas.ToList())))
            .Save(ArchivoDatos);
    }

    /// <summary>Convierte un objeto a XML con XmlSerializer (como hacen Personal y Reparaciones).</summary>
    private static XElement Serializa<T>(T objeto)
    {
        var doc = new XDocument();

        using (XmlWriter escritor = doc.CreateWriter())
        {
            new XmlSerializer(typeof(T)).Serialize(escritor, objeto);
        }

        return doc.Root!;
    }

    /// <summary>Recupera un objeto guardado con <see cref="Serializa"/>. Si la sección no existe, devuelve uno vacío.</summary>
    private static T Deserializa<T>(XElement? seccion) where T : new()
    {
        XElement? contenido = seccion?.Elements().FirstOrDefault();

        if (contenido is null)
        {
            return new T();
        }

        using (XmlReader lector = contenido.CreateReader())
        {
            return (T)(new XmlSerializer(typeof(T)).Deserialize(lector)
                            ?? throw new XmlException($"XML: no se pudo leer {seccion!.Name}"));
        }
    }

    /// <summary>Guarda los datos (botón Guardar del menú lateral).</summary>
    private void OnGuardar()
    {
        try
        {
            this.GuardaDatos();
            this.guardarAlSalir = true;
            this.aviso = "Datos guardados.";
        }
        catch (IOException exc)
        {
            this.aviso = "Error al guardar: " + exc.Message;
        }

        this.ActualizaResumen();
    }

    /// <summary>Guarda los datos al cerrar, salvo que la carga hubiera fallado.</summary>
    private void OnCerrando()
    {
        if (this.guardarAlSalir)
        {
            this.GuardaDatos();
        }
    }

    /// <summary>Muestra bajo el panel cuántos elementos hay y el último aviso.</summary>
    private void ActualizaResumen()
    {
        this.GetControl<TextBlock>("LblResumen").Text =
              Cuenta(this.clientes.All.Count(), "cliente", "clientes") + ", "
            + Cuenta(this.coches.Count, "coche", "coches") + ", "
            + Cuenta(this.personal.ListaPersonal.Count, "empleado", "empleados") + ", "
            + Cuenta(this.reparaciones.Todas.Count(), "reparación", "reparaciones")
            + (this.aviso.Length > 0 ? ". " + this.aviso : "");
    }

    /// <summary>Escribe una cantidad con su palabra en singular o en plural.</summary>
    private static string Cuenta(int n, string singular, string plural)
    {
        return $"{n} {(n == 1 ? singular : plural)}";
    }

    /// <summary>Nombre del archivo con todos los datos.</summary>
    private const string ArchivoDatos = "taller.xml";

    /// <summary>Elementos XML que agrupan las partes guardadas con XmlSerializer.</summary>
    private const string EtqPersonal = "Personal";
    private const string EtqReparaciones = "Reparaciones";

    /// <summary>Los clientes (parte de Clientes).</summary>
    private RegistroClientes clientes = new RegistroClientes();

    /// <summary>Los coches (parte de Coches).</summary>
    private GestorCoches coches = new GestorCoches();

    /// <summary>El personal (parte de Personal).</summary>
    private ContenedorDatos personal = new ContenedorDatos();

    /// <summary>Las reparaciones (parte de Reparaciones).</summary>
    private GestorReparaciones reparaciones = new GestorReparaciones(new List<Reparacion>());

    /// <summary>Si hay que guardar al salir.</summary>
    private bool guardarAlSalir;

    /// <summary>El último aviso para el usuario (carga, guardado...).</summary>
    private string aviso = "";
}
