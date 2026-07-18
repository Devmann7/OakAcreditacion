using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OakAcreditacion.Models;

namespace OakAcreditacion.Services;

public sealed class InvitadoService
{
    private readonly List<Invitado> _invitados = [];

    public IReadOnlyList<Invitado> Invitados => _invitados;

    public void CargarDesdeCsv(string ruta)
    {
        if (!File.Exists(ruta))
        {
            throw new FileNotFoundException(
                "No se encontró el archivo de invitados.",
                ruta
            );
        }

        _invitados.Clear();

        string[] lineas = File.ReadAllLines(ruta, Encoding.UTF8);

        foreach (string linea in lineas.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(linea))
            {
                continue;
            }

            string[] columnas = linea.Split(';');

            if (columnas.Length < 5)
            {
                continue;
            }

            _invitados.Add(new Invitado
            {
                Nombre = LimpiarCampoCsv(columnas[0]),
                Apellido = LimpiarCampoCsv(columnas[1]),
                Rut = RutService.Normalizar(LimpiarCampoCsv(columnas[2])),
                Email = LimpiarCampoCsv(columnas[3]),
                Universidad = LimpiarCampoCsv(columnas[4])
            });
        }
    }

    public Invitado? BuscarPorRut(string rut)
    {
        string normalizado = RutService.Normalizar(rut);

        return _invitados.FirstOrDefault(
            x => string.Equals(
                x.Rut,
                normalizado,
                StringComparison.OrdinalIgnoreCase
            )
        );
    }

    private static string LimpiarCampoCsv(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        return valor
            .Trim()
            .Trim('"')
            .Trim();
    }
}