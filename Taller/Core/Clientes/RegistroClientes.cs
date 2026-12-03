namespace Taller.Core;


using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using System.Xml.Serialization;


public class RegistroClientes
{
    private List<Cliente> listaClientes;
    public IEnumerable<Cliente> All => new List<Cliente>( this.listaClientes );
    
    public RegistroClientes()
    {
        this.listaClientes = new List<Cliente>();
    }

    public static RegistroClientes FromXml(XElement raiz)
    {
        RegistroClientes toret = new RegistroClientes();

        foreach(XElement c in raiz.Elements("Cliente"))
        {
            toret.Add(new Cliente(
                (string?) c.Element("Dni") ?? "",
                (string?) c.Element("Nombre") ?? "",
                (string?) c.Element("Email") ?? ""));
        }

        return toret;
    }

    public void Add(Cliente c)
    {
        this.listaClientes.Add(c);
    }

    public void Remove(Cliente c)
    {
        this.listaClientes.Remove(c);
    }

    public XElement ToXml()
    {
        XElement toret = new XElement("Clientes");

        foreach(Cliente c in this.listaClientes)
        {
            toret.Add(c.ToXml());
        }

        return toret;
    }

    public override string ToString()
    {
        return string.Join( "\n", this.listaClientes );
    }
}
