namespace Proyecto.Core.Models;

using System;
using System.Xml.Serialization;
using Taller.Core; // Cliente (parte de Clientes) y Personal (parte de Personal)
using Proyecto.Core.Models.Enum; // Para el Estado de Reparación

public class Reparacion
{
    public int Id { get; set; }
    // En el XML solo se guardan los DNI; al cargar se enlazan con los objetos reales
    [XmlIgnore] public Personal? TrabajadorEncargado { get; set; }
    [XmlIgnore] public Cliente Cliente { get; set; } = null!;
    public string DniTrabajador { get => TrabajadorEncargado?.Dni ?? _dniTrabajador; set => _dniTrabajador = value; }
    public string DniCliente { get => Cliente?.Dni ?? _dniCliente; set => _dniCliente = value; }
    private string _dniTrabajador = string.Empty;
    private string _dniCliente = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public DateTime FechaInicial { get; set; } = DateTime.Now;
    public DateTime? FechaFinal { get; set; }
    public string Notas { get; set; } = string.Empty;
    public EstadoReparacion Estado { get; set; } = EstadoReparacion.Pendiente;

    public Reparacion() { }

    public Reparacion(int id, Personal? trabajador, Cliente cliente, string asunto, DateTime fechaInicial, DateTime? fechaFinal, string notas, EstadoReparacion estado)
    {
        Id = id;
        TrabajadorEncargado = trabajador;
        Cliente = cliente;
        Asunto = asunto;
        FechaInicial = fechaInicial;
        FechaFinal = fechaFinal;
        Notas = notas;
        Estado = estado;
    }

    public override string ToString()
    {
        string fechaFinStr = FechaFinal.HasValue ? FechaFinal.Value.ToString("dd/MM/yyyy") : "En proceso";
        return $"[#{Id}] [{Estado}] {Asunto} | Cliente: {Cliente?.Nombre} | Mecánico: {TrabajadorEncargado?.Nombre} | Inicio: {FechaInicial:dd/MM/yyyy} | Fin: {fechaFinStr}";
    }
}