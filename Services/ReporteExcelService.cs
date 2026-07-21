using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace OakAcreditacion.Services;

public sealed class ReporteExcelService
{
    public bool Exportar(out string mensaje)
    {
        try
        {
            string? oneDrive =
                ConfiguracionService.BuscarCarpetaOneDrive();

            if (string.IsNullOrWhiteSpace(oneDrive))
            {
                mensaje = "No se encontró la carpeta de OneDrive.";
                return false;
            }

            string carpetaAcreditaciones = Path.Combine(
                oneDrive,
                "OAK",
                "acreditaciones"
            );

            if (!Directory.Exists(carpetaAcreditaciones))
            {
                mensaje = "No existe la carpeta de acreditaciones.";
                return false;
            }

            string[] archivos = Directory.GetFiles(
                carpetaAcreditaciones,
                "acreditaciones_*.csv"
            );

            if (archivos.Length == 0)
            {
                mensaje = "No se encontraron archivos CSV de los counters.";
                return false;
            }

            var registros = new List<RegistroReporte>();

            foreach (string archivo in archivos)
            {
                string[] lineas;

                try
                {
                    lineas = File.ReadAllLines(archivo);
                }
                catch
                {
                    continue;
                }

                foreach (string linea in lineas.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(linea))
                        continue;

                    string[] columnas = linea.Split(';');

                    if (columnas.Length < 5)
                        continue;

                    DateTime.TryParse(
                        columnas[0].Trim(),
                        CultureInfo.CurrentCulture,
                        DateTimeStyles.None,
                        out DateTime fechaHora
                    );

                    registros.Add(new RegistroReporte
                    {
                        FechaHora = fechaHora,
                        Codigo = columnas[1].Trim(),
                        Nombre = columnas[2].Trim(),
                        Universidad = columnas[3].Trim(),
                        Equipo = columnas[4].Trim()
                    });
                }
            }

            if (registros.Count == 0)
            {
                mensaje = "Los CSV no contienen acreditaciones válidas.";
                return false;
            }

            // Evita duplicados por código.
            List<RegistroReporte> consolidados = registros
                .GroupBy(
                    registro => NormalizarCodigo(registro.Codigo),
                    StringComparer.OrdinalIgnoreCase
                )
                .Select(grupo => grupo
                    .OrderBy(registro => registro.FechaHora)
                    .First())
                .OrderBy(registro => registro.FechaHora)
                .ToList();

            string carpetaReportes = Path.Combine(
                oneDrive,
                "OAK",
                "reportes"
            );

            Directory.CreateDirectory(carpetaReportes);

            string nombreArchivo =
                $"Reporte_Acreditaciones_{DateTime.Now:yyyy-MM-dd_HHmm}.xlsx";

            string rutaReporte = Path.Combine(
                carpetaReportes,
                nombreArchivo
            );

            using var libro = new XLWorkbook();

            CrearHojaDetalle(libro, consolidados);
            CrearHojaResumen(libro, consolidados);
            CrearHojaPorEquipo(libro, consolidados);
            CrearHojaPorUniversidad(libro, consolidados);

            libro.SaveAs(rutaReporte);

            mensaje =
                $"Reporte generado correctamente.\n" +
                $"{consolidados.Count} acreditaciones consolidadas.\n" +
                $"{rutaReporte}";

            return true;
        }
        catch (Exception ex)
        {
            mensaje = $"Error al generar el reporte: {ex.Message}";
            return false;
        }
    }

    private static void CrearHojaDetalle(
        XLWorkbook libro,
        IReadOnlyList<RegistroReporte> registros)
    {
        IXLWorksheet hoja = libro.Worksheets.Add("Acreditaciones");

        hoja.Cell("A1").Value = "Fecha";
        hoja.Cell("B1").Value = "Hora";
        hoja.Cell("C1").Value = "Código";
        hoja.Cell("D1").Value = "Nombre";
        hoja.Cell("E1").Value = "Universidad";
        hoja.Cell("F1").Value = "Counter";

        int fila = 2;

        foreach (RegistroReporte registro in registros)
        {
            hoja.Cell(fila, 1).Value = registro.FechaHora;
            hoja.Cell(fila, 1).Style.DateFormat.Format = "dd-MM-yyyy";

            hoja.Cell(fila, 2).Value = registro.FechaHora;
            hoja.Cell(fila, 2).Style.DateFormat.Format = "HH:mm:ss";

            hoja.Cell(fila, 3).Value = registro.Codigo;
            hoja.Cell(fila, 4).Value = registro.Nombre;
            hoja.Cell(fila, 5).Value = registro.Universidad;
            hoja.Cell(fila, 6).Value = registro.Equipo;

            fila++;
        }

        FormatearHoja(hoja, 6);
    }

    private static void CrearHojaResumen(
        XLWorkbook libro,
        IReadOnlyList<RegistroReporte> registros)
    {
        IXLWorksheet hoja = libro.Worksheets.Add("Resumen");

        hoja.Cell("A1").Value = "REPORTE DE ACREDITACIONES";
        hoja.Range("A1:B1").Merge();

        hoja.Cell("A3").Value = "Fecha de generación";
        hoja.Cell("B3").Value = DateTime.Now;
        hoja.Cell("B3").Style.DateFormat.Format = "dd-MM-yyyy HH:mm:ss";

        hoja.Cell("A4").Value = "Total acreditados";
        hoja.Cell("B4").Value = registros.Count;

        hoja.Cell("A5").Value = "Cantidad de counters";
        hoja.Cell("B5").Value = registros
            .Select(registro => registro.Equipo)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        hoja.Range("A1:B1").Style.Font.Bold = true;
        hoja.Range("A1:B1").Style.Font.FontSize = 16;

        hoja.Columns().AdjustToContents();
    }

    private static void CrearHojaPorEquipo(
        XLWorkbook libro,
        IReadOnlyList<RegistroReporte> registros)
    {
        IXLWorksheet hoja = libro.Worksheets.Add("Por Counter");

        hoja.Cell("A1").Value = "Counter";
        hoja.Cell("B1").Value = "Total acreditaciones";

        int fila = 2;

        foreach (var grupo in registros
                     .GroupBy(registro => registro.Equipo)
                     .OrderBy(grupo => grupo.Key))
        {
            hoja.Cell(fila, 1).Value = grupo.Key;
            hoja.Cell(fila, 2).Value = grupo.Count();
            fila++;
        }

        FormatearHoja(hoja, 2);
    }

    private static void CrearHojaPorUniversidad(
        XLWorkbook libro,
        IReadOnlyList<RegistroReporte> registros)
    {
        IXLWorksheet hoja = libro.Worksheets.Add("Por Universidad");

        hoja.Cell("A1").Value = "Universidad";
        hoja.Cell("B1").Value = "Total acreditaciones";

        int fila = 2;

        foreach (var grupo in registros
                     .GroupBy(registro => registro.Universidad)
                     .OrderByDescending(grupo => grupo.Count()))
        {
            hoja.Cell(fila, 1).Value = grupo.Key;
            hoja.Cell(fila, 2).Value = grupo.Count();
            fila++;
        }

        FormatearHoja(hoja, 2);
    }

    private static void FormatearHoja(
        IXLWorksheet hoja,
        int cantidadColumnas)
    {
        IXLRange encabezado =
            hoja.Range(1, 1, 1, cantidadColumnas);

        encabezado.Style.Font.Bold = true;
        encabezado.Style.Fill.BackgroundColor =
            XLColor.LightGray;

        hoja.SheetView.FreezeRows(1);
        hoja.RangeUsed()?.SetAutoFilter();
        hoja.Columns().AdjustToContents();
    }

    private static string NormalizarCodigo(string codigo)
    {
        return new string(
            codigo
                .Where(char.IsLetterOrDigit)
                .Select(char.ToUpperInvariant)
                .ToArray()
        );
    }

    private sealed class RegistroReporte
    {
        public DateTime FechaHora { get; init; }

        public string Codigo { get; init; } = string.Empty;

        public string Nombre { get; init; } = string.Empty;

        public string Universidad { get; init; } = string.Empty;

        public string Equipo { get; init; } = string.Empty;
    }
}