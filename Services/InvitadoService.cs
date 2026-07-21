using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OakAcreditacion.Models;
using ClosedXML.Excel;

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

        var invitadosNuevos = new List<Invitado>();

        using var archivo = new FileStream(
            ruta,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete
        );

        using var lector = new StreamReader(
            archivo,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true
        );

        // Omite el encabezado.
        _ = lector.ReadLine();

        while (lector.ReadLine() is string linea)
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

            invitadosNuevos.Add(new Invitado
            {
                Nombre = LimpiarCampoCsv(columnas[0]),
                Apellido = LimpiarCampoCsv(columnas[1]),
                Rut = NormalizarCodigo(
                    LimpiarCampoCsv(columnas[2])
                ),
                Email = LimpiarCampoCsv(columnas[3]),
                Universidad = LimpiarCampoCsv(columnas[4])
            });
        }

        if (invitadosNuevos.Count == 0)
        {
            throw new InvalidDataException(
                "El archivo no contiene invitados válidos."
            );
        }

        /*
        * La base activa solo se reemplaza después de que
        * el archivo fue leído correctamente.
        */
        _invitados.Clear();
        _invitados.AddRange(invitadosNuevos);
    }

    public void CargarDesdeExcel(string ruta)
    {
        if (!File.Exists(ruta))
        {
            throw new FileNotFoundException(
                "No se encontró el archivo Excel de invitados.",
                ruta
            );
        }
        var invitadosNuevos = new List<Invitado>();
        using var libro = new XLWorkbook(ruta);
        var hoja = libro.Worksheets.First();

        foreach (var fila in hoja.RowsUsed().Skip(1))
        {
            string nombre = fila.Cell(1).GetString().Trim();
            string apellido = fila.Cell(2).GetString().Trim();
            string codigo = fila.Cell(3).GetString().Trim();
            string email = fila.Cell(4).GetString().Trim();
            string universidad = fila.Cell(5).GetString().Trim();

            if (string.IsNullOrWhiteSpace(codigo))
            {
                continue;
            }

            invitadosNuevos.Add(new Invitado
            {
                Nombre = nombre,
                Apellido = apellido,
                Rut = NormalizarCodigo(codigo),
                Email = email,
                Universidad = universidad
            });
        }

        if (invitadosNuevos.Count == 0)
        {
            throw new InvalidDataException(
                "El archivo Excel no contiene invitados válidos."
            );
        }

        _invitados.Clear();
        _invitados.AddRange(invitadosNuevos);
    }    

    public Invitado? BuscarPorRut(string codigo)
    {
        string valorBuscado = NormalizarCodigo(codigo);

        return Invitados.FirstOrDefault(invitado =>
            NormalizarCodigo(invitado.Rut) == valorBuscado
        );
    }

    private static string NormalizarCodigo(string? valor)
    {
        return (valor ?? string.Empty)
            .Trim()
            .ToUpperInvariant();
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