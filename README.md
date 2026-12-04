# Taller — proyecto unificado (fase 2)

Aplicación de gestión de un taller de coches: clientes, coches, personal,
reparaciones, búsquedas y gráficos. C# / .NET 10 / Avalonia 12.

Une el código de las seis partes de la fase 1 sin sus clases falsas,
con cambios mínimos para que encajen, y con la interfaz de la
propuesta de unión (menú lateral y vistas en el panel derecho).
No se añade ninguna clase al código de las partes.

## Ejecución

Desde esta carpeta (la que contiene `Taller.slnx`):

```bash
dotnet run --project Taller     # la aplicación
dotnet test                     # todas las pruebas (Búsquedas y Coches)
```

Todos los datos se leen de un único archivo, `taller.xml`, en la carpeta desde
la que se ejecuta. Al cerrar, los cambios se guardan en ese mismo archivo.
También se puede guardar con el botón *💾 Guardar* del menú lateral.

- **Con `taller.xml`:** el que acompaña al proyecto trae datos de demostración
  (5 clientes, 3 empleados, 4 coches y 8 reparaciones).
- **Sin `taller.xml`:** la aplicación arranca sin datos.

## Estructura

```
Taller/
├── Core/
│   ├── Clientes/          Parte de Clientes:   Cliente, RegistroClientes
│   ├── Coches/            Parte de Coches:     Coche, GestorCoches
│   ├── Personal/          Parte de Personal:   Persona, Personal, ContenedorDatos
│   ├── Reparaciones/      Parte de Reparaciones: Reparacion, EstadoReparacion,
│   │                                         GestorReparaciones, XmlRepository
│   └── Busquedas/         Parte de Búsquedas:  Buscador, FiltroReparaciones, enumerados
├── Utils/                 Parte de Personal:   ValidadorComun, PersistenciaXML, DTOs
├── Views/                 Interfaz de la propuesta de unión
│   ├── MainWindow         Menú lateral (SplitView) y panel de contenido;
│   │                      crea las clases de cada parte y carga/guarda taller.xml
│   ├── VistaClientes      Búsqueda + gestión + reparaciones del cliente
│   ├── VistaPersonal      Búsqueda + gestión + tickets del empleado
│   ├── VistaCoches        Filtro + gestión
│   ├── VistaReparaciones  Búsqueda (texto, cliente, trabajador, estado, fechas) + gestión
│   ├── Estadisticas       Parte de Estadísticas (gráficos OxyPlot)
│   └── PersonaDlg, CocheDlg, ReparacionDlg, MensajeDlg   Diálogos modales
├── Program.cs, app.manifest
└── Taller.csproj
Tests/                     Pruebas NUnit de Búsquedas
TestsCoches/               Pruebas xUnit de la parte de Coches (sin cambios)
taller.xml                 Datos de demostración
```

## Cómo se unen las partes

- **Una clase por entidad: la de su responsable.** Las copias que cada uno hizo
  para probar su parte (sus clases falsas) se han eliminado:
  `Clases_Apoyo` de Reparaciones, los `Cliente`, `Reparacion` y `Registro*` de Personal,
  y la `Reparacion` de prueba de Estadísticas.
- **La ventana principal** crea una sola vez `RegistroClientes`, `ContenedorDatos`,
  `GestorCoches` y `GestorReparaciones`, y pasa a cada vista los que necesita.
  `ContenedorDatos` y `GestorReparaciones` comparten la misma lista de reparaciones.
  Las búsquedas crean un `Buscador` con los datos actuales.
- **Un único XML** (lo carga y lo guarda la ventana principal). Cada parte se guarda con su propio mecanismo:
  - Clientes y Coches con su `ToXml()`.
  - Personal (con su DTO) y Reparaciones con `XmlSerializer`, igual que hacían.

  Las reparaciones guardan el DNI del cliente y del trabajador, y al cargar se
  enlazan con los objetos reales.
- **No hace falta "papel y boli".**
  - El cliente y el trabajador de una reparación se eligen de una lista.
  - Cada búsqueda está dentro de su vista de gestión.
  - Desde un cliente se ven sus reparaciones, y desde un empleado sus tickets.

## Cambios hechos al código de cada parte

Todos los cambios son menores. Se pueden ver comparando con la fase 1.

| Parte | Cambios |
| --- | --- |
| Clientes | Eliminado el campo `root` de `RegistroClientes`, que no se usaba. `Nombre` y `Email` con `set`, para modificar un cliente sin romper sus reparaciones. El constructor de `RegistroClientes` ya no lee `clientes.xml` (lo hacía con `XmlSerializer`, que no podía crear un `Cliente`). Nuevo `RegistroClientes.FromXml()`, el inverso de su `ToXml()`. |
| Coches | `GestorCoches.Guarda()` separado en `ToXml()` + guardar, y `Recupera(XElement)` además de `Recupera(fichero)`, para guardar dentro del XML único. `Coche` y las pruebas, sin cambios. |
| Personal | `ContenedorDatos` usa la `Reparacion` real: renombrados `Empleado` → `TrabajadorEncargado`, `FechaInicio/Fin` → `FechaInicial/Final`, y al recrear una reparación conserva su `Id` y su `Estado`. Corregidos tres errores: `EliminarPersonal` comparaba un `Personal` con un DNI, `ActualizarPersonal` buscaba el email repetido solo en la misma persona y comparaba una lista con un asunto. `ActualizarPersonal` modifica el mismo objeto en vez de sustituirlo, para que sus reparaciones lo sigan viendo. |
| Reparaciones | Usa el `Cliente` y el `Personal` reales, en lugar de sus clases de apoyo. `TrabajadorEncargado` admite `null`, porque Personal deja sin trabajador las reparaciones al eliminar un empleado. Para el XML, `Cliente` y `TrabajadorEncargado` llevan `[XmlIgnore]` y se guardan `DniCliente`/`DniTrabajador`. Nuevo constructor `GestorReparaciones(List<Reparacion>)` para trabajar sobre los datos del XML único. |
| Búsquedas | `Buscador` usa los nombres reales: `Personal`, `TrabajadorEncargado`, `FechaInicial`, `Estado`. `Coincide()` recibe DNI, nombre y email, porque `Cliente` y `Personal` ya no comparten clase base. |
| Estadísticas | La vista `Estadisticas` de la propuesta de unión, con `ObtenerDatosDePrueba()` y su `Reparacion` de prueba sustituidos por las reparaciones reales (`r.NombreCliente` → `r.Cliente.Nombre`). Ejes de categorías de arriba abajo y gráficos visibles al abrir la vista. |

## Interfaz

La de la propuesta de unión: `MainWindow` con un menú lateral plegable (☰) y,
a la derecha, la vista elegida (un `UserControl`). Sobre ella:

- Las vistas de Clientes, Coches, Personal y Reparaciones, que en la propuesta
  estaban "en construcción", tienen ahora la gestión de cada parte, con el
  mismo estilo de tarjetas que la vista de Estadísticas.
- No hay botón de Búsquedas: cada búsqueda está dentro de su vista de gestión.
- Botón *💾 Guardar* en el menú lateral y, bajo el panel, un resumen de los
  datos con el último aviso.
