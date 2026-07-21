using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OakAcreditacion.Models;

namespace OakAcreditacion.Services;

public sealed class RegistroAcreditacionService
{
    private readonly string _rutaCarpetaAcreditaciones;
    private readonly string _nombreEquipo;

    public RegistroAcreditacionService()
    {
        _nombreEquipo = ObtenerNombreEquipoSeguro();

        string? rutaOneDrive =
            ConfiguracionService.BuscarCarpetaOneDrive();

        if (string.IsNullOrWhiteSpace(rutaOneDrive))
        {
            throw new DirectoryNotFoundException(
                "No fue posible encontrar la carpeta local de OneDrive."
            );
        }

        _rutaCarpetaAcreditaciones = Path.Combine(
            rutaOneDrive,
            "OAK",
            "acreditaciones"
        );

        Directory.CreateDirectory(_rutaCarpetaAcreditaciones);
    }

    public bool Registrar(
        Invitado invitado,
        string codigo,
        DateTime fechaAcreditacion,
        out string mensaje
    )
    {
        try
        {
            if (invitado is null)
            {
                mensaje = "El invitado no puede ser nulo.";
                return false;
            }

            string nombreArchivo =
                $"acreditaciones_{SanitizarNombreArchivo(_nombreEquipo)}.csv";

            string rutaArchivo = Path.Combine(
                _rutaCarpetaAcreditaciones,
                nombreArchivo
            );

            bool archivoNuevo = !File.Exists(rutaArchivo);

            using var stream = new FileStream(
                rutaArchivo,
                FileMode.Append,
                FileAccess.Write,
                FileShare.Read
            );

            using var writer = new StreamWriter(
                stream,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)
            );

            if (archivoNuevo)
            {
                writer.WriteLine(
                    "FechaHora;Codigo;Nombre;Universidad;Equipo"
                );
            }

            string linea = string.Join(
                ";",
                EscaparCsv(
                    fechaAcreditacion.ToString(
                        "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture
                    )
                ),
                EscaparCsv(codigo),
                EscaparCsv(invitado.NombreCompleto),
                EscaparCsv(invitado.Universidad),
                EscaparCsv(_nombreEquipo)
            );

            writer.WriteLine(linea);
            writer.Flush();

            mensaje =
                $"Acreditación registrada en {nombreArchivo}.";

            return true;
        }
        catch (Exception ex)
        {
            mensaje =
                $"No se pudo registrar la acreditación: {ex.Message}";

            return false;
        }
    }

    public bool YaFueAcreditado(
        string codigo,
        out string detalleAcreditacion
    )
    {
        detalleAcreditacion = string.Empty;

        try
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return false;
            }

            string codigoNormalizado = NormalizarCodigo(codigo);

            if (!Directory.Exists(_rutaCarpetaAcreditaciones))
            {
                return false;
            }

            string[] archivos = Directory.GetFiles(
                _rutaCarpetaAcreditaciones,
                "acreditaciones_*.csv",
                SearchOption.TopDirectoryOnly
            );

            foreach (string archivo in archivos)
            {
                string[] lineas;

                try
                {
                    lineas = File.ReadAllLines(archivo);
                }
                catch (IOException)
                {
                    continue;
                }

                foreach (string linea in lineas.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(linea))
                    {
                        continue;
                    }

                    string[] columnas = SepararLineaCsv(linea);

                    if (columnas.Length < 5)
                    {
                        continue;
                    }

                    string codigoRegistrado =
                        NormalizarCodigo(columnas[1]);

                    if (!string.Equals(
                            codigoRegistrado,
                            codigoNormalizado,
                            StringComparison.OrdinalIgnoreCase
                        ))
                    {
                        continue;
                    }

                    string fechaHora = columnas[0];
                    string nombre = columnas[2];
                    string equipo = columnas[4];

                    detalleAcreditacion =
                        $"El invitado ya fue acreditado.\n\n" +
                        $"Nombre: {nombre}\n" +
                        $"Fecha y hora: {fechaHora}\n" +
                        $"Equipo: {equipo}";

                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            detalleAcreditacion =
                $"No se pudo verificar la acreditación previa: {ex.Message}";

            return false;
        }
    }

    private static string EscaparCsv(string? valor)
    {
        string texto = valor?.Trim() ?? string.Empty;

        bool requiereComillas =
            texto.Contains(';') ||
            texto.Contains('"') ||
            texto.Contains('\r') ||
            texto.Contains('\n');

        if (texto.Contains('"'))
        {
            texto = texto.Replace("\"", "\"\"");
        }

        return requiereComillas
            ? $"\"{texto}\""
            : texto;
    }

    private static string ObtenerNombreEquipoSeguro()
    {
        string nombre =
            Environment.MachineName?.Trim() ?? string.Empty;

        return string.IsNullOrWhiteSpace(nombre)
            ? "EQUIPO-DESCONOCIDO"
            : nombre;
    }

    private static string SanitizarNombreArchivo(string valor)
    {
        string resultado = valor;

        foreach (char caracterInvalido in Path.GetInvalidFileNameChars())
        {
            resultado = resultado.Replace(
                caracterInvalido,
                '_'
            );
        }

        return string.IsNullOrWhiteSpace(resultado)
            ? "EQUIPO-DESCONOCIDO"
            : resultado;
    }

    private static string NormalizarCodigo(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return string.Empty;
        }

        return new string(
            codigo
                .Trim()
                .Where(char.IsLetterOrDigit)
                .Select(char.ToUpperInvariant)
                .ToArray()
        );
    }

    private static string[] SepararLineaCsv(string linea)
    {
        var columnas =
            new System.Collections.Generic.List<string>();

        var actual = new StringBuilder();
        bool dentroDeComillas = false;

        for (int i = 0; i < linea.Length; i++)
        {
            char caracter = linea[i];

            if (caracter == '"')
            {
                if (
                    dentroDeComillas &&
                    i + 1 < linea.Length &&
                    linea[i + 1] == '"'
                )
                {
                    actual.Append('"');
                    i++;
                }
                else
                {
                    dentroDeComillas = !dentroDeComillas;
                }

                continue;
            }

            if (caracter == ';' && !dentroDeComillas)
            {
                columnas.Add(actual.ToString().Trim());
                actual.Clear();
                continue;
            }

            actual.Append(caracter);
        }

        columnas.Add(actual.ToString().Trim());

        return columnas.ToArray();
    }
}