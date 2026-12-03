namespace Tests {
    using System;
    using System.Collections.Generic;
    using Proyecto.Core.Models;
    using Proyecto.Core.Models.Enum;
    using Proyecto.Core.Services;
    using Taller.Core;


    /// <summary>
    /// Datos de ejemplo para las pruebas de unidad: así cada test parte
    /// siempre de los mismos datos, sin depender de ningún archivo.
    /// Son los mismos que los del taller.xml de demostración.
    /// Se dan de alta con las operaciones de cada parte (RegistroClientes,
    /// ContenedorDatos y GestorReparaciones).
    /// </summary>
    public static class DatosEjemplo {
        /// <summary>
        /// Crea 5 clientes, 3 empleados y 8 reparaciones (3 pendientes), de 2025 y 2026.
        /// Personal y Reparaciones comparten la lista de reparaciones, como en la aplicación.
        /// </summary>
        /// <param name="clientes">Los clientes creados.</param>
        /// <param name="personal">El personal creado.</param>
        /// <param name="reparaciones">Las reparaciones creadas.</param>
        public static void Crea(out RegistroClientes clientes, out ContenedorDatos personal,
                                out GestorReparaciones reparaciones)
        {
            var listaReparaciones = new List<Reparacion>();

            clientes = new RegistroClientes();
            personal = new ContenedorDatos( new List<Personal>(), listaReparaciones, new List<Cliente>() );
            reparaciones = new GestorReparaciones( listaReparaciones );

            var c1 = new Cliente( "11111111H", "Ana Pérez López", "ana@correo.com" );
            var c2 = new Cliente( "22222222J", "Brais Otero Vila", "brais@correo.com" );
            var c3 = new Cliente( "33333333P", "Carmen Rial Souto", "carmen@uvigo.gal" );
            var c4 = new Cliente( "44444444A", "David Pérez Gil", "david@correo.com" );
            var c5 = new Cliente( "55555555K", "Elena Castro Mato", "elena@uvigo.gal" );

            foreach(Cliente c in new []{ c1, c2, c3, c4, c5 }) {
                clientes.Add( c );
            }

            personal.AñadirPersonal( "90000001N", "Xoán Fernández", "xoan@taller.com" );
            personal.AñadirPersonal( "90000002J", "Lucía Martínez", "lucia@taller.com" );
            personal.AñadirPersonal( "90000003Z", "Manuel Iglesias", "manuel@taller.com" );

            Personal e1 = personal.ListaPersonal[ 0 ];
            Personal e2 = personal.ListaPersonal[ 1 ];
            Personal e3 = personal.ListaPersonal[ 2 ];

            Alta( reparaciones, e1, c1, "Cambio de aceite", new DateTime( 2025, 3, 10 ), new DateTime( 2025, 3, 10 ), "Aceite 5W30" );
            Alta( reparaciones, e2, c2, "Frenos delanteros", new DateTime( 2025, 6, 2 ), new DateTime( 2025, 6, 4 ), "Pastillas y discos" );
            Alta( reparaciones, e1, c3, "Revisión ITV", new DateTime( 2025, 11, 20 ), new DateTime( 2025, 11, 21 ), "" );
            Alta( reparaciones, e3, c1, "Embrague", new DateTime( 2026, 1, 15 ), new DateTime( 2026, 1, 22 ), "Kit completo" );
            Alta( reparaciones, e2, c4, "Cambio de neumáticos", new DateTime( 2026, 5, 5 ), new DateTime( 2026, 5, 5 ), "4 neumáticos de invierno" );
            Alta( reparaciones, e3, c5, "Ruido en la dirección", new DateTime( 2026, 9, 28 ), null, "Pendiente de pieza" );
            Alta( reparaciones, e1, c2, "Batería", new DateTime( 2026, 10, 14 ), null, "No arranca en frío" );
            Alta( reparaciones, e2, c1, "Aire acondicionado", new DateTime( 2026, 10, 19 ), null, "Recarga de gas" );
        }

        /// <summary>Da de alta una reparación: terminada si tiene fecha de fin, pendiente si no.</summary>
        static void Alta(GestorReparaciones reparaciones, Personal trabajador, Cliente cliente, string asunto,
                         DateTime inicio, DateTime? fin, string notas)
        {
            var estado = fin is null ? EstadoReparacion.Pendiente : EstadoReparacion.Terminada;

            reparaciones.Alta( new Reparacion( 0, trabajador, cliente, asunto, inicio, fin, notas, estado ) );
        }
    }
}
