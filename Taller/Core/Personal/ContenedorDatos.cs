using System.Collections.Generic;
using System.Linq;
using Taller.Utils;
using Proyecto.Core.Models; // Reparacion (parte de Reparaciones)

namespace Taller.Core;

public class ContenedorDatos{

    private List<Personal> _listaPersonal;
    private List<Reparacion> _listaReparaciones;
    private List<Cliente> _listaClientes;

    public IReadOnlyList<Personal> ListaPersonal => _listaPersonal;
    public IReadOnlyList<Reparacion> ListaReparaciones => _listaReparaciones;
    public IReadOnlyList<Cliente> ListaClientes => _listaClientes;

    public ContenedorDatos()
    {
        this._listaPersonal = [];
        this._listaReparaciones = [];
        this._listaClientes = [];
    }
    
    public ContenedorDatos(List<Personal> personal, List<Reparacion> reparaciones, List<Cliente> clientes)
    {
        this._listaPersonal = personal;
        this._listaReparaciones = reparaciones;
        this._listaClientes = clientes;
    }

    public CodigoValidacion AñadirPersonal(string dni, string nombre, string email, List<string>? reparacionesAsignadas = null)
    {
        CodigoValidacion temp = ValidadorComun.ComprobarDni(dni);
        if(!temp.Equals(CodigoValidacion.Ok)){
            return temp;
        }

        IQueryable<Personal> query = _listaPersonal.AsQueryable();
        if(query.Where( p => p.Dni.Equals(dni)).ToList().Count > 0){
            return CodigoValidacion.DniDuplicated;
        }

        temp = ValidadorComun.ComprobarNombre(nombre);
        if(!temp.Equals(CodigoValidacion.Ok)){
            return temp;
        }

        temp = ValidadorComun.ComprobarEmail(email);
        if(!temp.Equals(CodigoValidacion.Ok)){
            return temp;
        }

        if(query.Where( p => p.Email.Equals(email)).ToList().Count > 0){
            return CodigoValidacion.EmailDuplicated;
        }

        Personal nuevoPersonal = new(dni, nombre.Trim(), email);
        _listaPersonal.Add(nuevoPersonal);

        if (reparacionesAsignadas is not null)
        {
            List<Reparacion> listaReparacionesAModificar =
                        [.. _listaReparaciones.Where( r => reparacionesAsignadas.Contains(r.Asunto))];

            foreach (Reparacion anteriorReparacion in listaReparacionesAModificar)
            {
                _listaReparaciones.Remove(anteriorReparacion);
                _listaReparaciones.Add( new Reparacion(
                    anteriorReparacion.Id,
                    nuevoPersonal,
                    anteriorReparacion.Cliente,
                    anteriorReparacion.Asunto,
                    anteriorReparacion.FechaInicial,
                    anteriorReparacion.FechaFinal,
                    anteriorReparacion.Notas,
                    anteriorReparacion.Estado
                ));
            }
        }
        return CodigoValidacion.Ok;
    }

    public CodigoValidacion EliminarPersonal(string dni)
    {
        List<Personal> queryList = [.. _listaPersonal.AsQueryable().Where( p => p.Dni.Equals(dni) )];

        if (queryList.Count == 0) {return CodigoValidacion.PersonalNotFound;}
        

        List<Reparacion> reparacionesAsignadas = [ .._listaReparaciones.AsQueryable()
                                                        .Where( r => r.TrabajadorEncargado != null && r.TrabajadorEncargado.Dni.Equals(dni) )];
        foreach (Reparacion r in reparacionesAsignadas)
        {
            _listaReparaciones.Remove(r);
            _listaReparaciones.Add(new Reparacion(
                r.Id,
                null,
                r.Cliente,
                r.Asunto,
                r.FechaInicial,
                r.FechaFinal,
                r.Notas,
                r.Estado
            ));
        }

        if (_listaPersonal.RemoveAll( p => p.Dni.Equals(dni) ) > 0) {return CodigoValidacion.Ok;}
        else {return CodigoValidacion.PersonalDeleteUnexpected;}
    }

    public CodigoValidacion ActualizarPersonal(string dni, string nombre, string email, List<string>? reparacionesAsignadas = null)
    {
        IQueryable<Personal> query = _listaPersonal.AsQueryable();

        //Comprobar que existe Personal y es único
        List<Personal> queryList = [.. query.Where( p => p.Dni.Equals(dni))];
        if (queryList.Count == 0) {return CodigoValidacion.PersonalNotFound;}
        if (queryList.Count > 1) {return CodigoValidacion.PersonalDuplicated;}

        //Comprobar que al menos 1 atributo es distinto a los originales
        Personal datosOriginales = queryList[0];
        if (datosOriginales.Nombre.Equals(nombre)
            && datosOriginales.Email.Equals(email))
        {
            return CodigoValidacion.PersonalModificationSameValues;
        }

        CodigoValidacion temp = ValidadorComun.ComprobarNombre(nombre);
        if (!temp.Equals(CodigoValidacion.Ok)){
            return temp;
        }

        //Si Email nuevo == Email actual => OK
        // Si Email nuevo == Email de OTRO usuario => MAL, EmailDuplicated
        if (!datosOriginales.Email.Equals(email))
        {
            if(query.Where( p => p.Email.Equals(email)).ToList().Count != 0)
            {
                return CodigoValidacion.EmailDuplicated;
            }

            temp = ValidadorComun.ComprobarEmail(email);
            if(!temp.Equals(CodigoValidacion.Ok)) return temp;
        }

        datosOriginales.Nombre = nombre;
        datosOriginales.Email = email;
        Personal nuevoPersonal = datosOriginales;

        if (reparacionesAsignadas is not null)
        {
            //Desasignar reparaciones originales
            List<Reparacion> reparacionesAActualizar = [.. _listaReparaciones.Where( r => r.TrabajadorEncargado != null
                                                                    && r.TrabajadorEncargado.Dni.Equals(datosOriginales.Dni))];

            foreach (Reparacion r in reparacionesAActualizar)
            {
                _listaReparaciones.Remove(r);
                _listaReparaciones.Add(new Reparacion(
                    r.Id,
                    null,
                    r.Cliente,
                    r.Asunto,
                    r.FechaInicial,
                    r.FechaFinal,
                    r.Notas,
                    r.Estado
                ));
            }
            
            //Actualizar reparaciones asignadas
            reparacionesAActualizar = [.. _listaReparaciones.Where( r => reparacionesAsignadas.Contains(r.Asunto))];

            foreach (Reparacion r in reparacionesAActualizar)
            {
                _listaReparaciones.Remove(r);
                _listaReparaciones.Add(new Reparacion(
                    r.Id,
                    nuevoPersonal,
                    r.Cliente,
                    r.Asunto,
                    r.FechaInicial,
                    r.FechaFinal,
                    r.Notas,
                    r.Estado
                ));
            }
        }
        return CodigoValidacion.Ok;
    }
}