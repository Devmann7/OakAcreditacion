using System;
using System.IO;
using System.Runtime.InteropServices;

namespace OakAcreditacion.Services;

public sealed class BrotherPrintService
{
    public bool ImprimirPrueba(
        string nombre,
        string universidad,
        string contenidoQr,
        out string mensaje)
    {
        mensaje = string.Empty;

        if (!OperatingSystem.IsWindows())
        {
            mensaje = "La impresión Brother solo está disponible en Windows.";
            return false;
        }

        string rutaPlantilla = Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            "EtiquetaAcreditacion.lbx");

        if (!File.Exists(rutaPlantilla))
        {
            mensaje = $"No se encontró la plantilla:\n{rutaPlantilla}";
            return false;
        }

        Type? tipoDocumento = Type.GetTypeFromProgID("bpac.Document");

        if (tipoDocumento is null)
        {
            mensaje = "b-PAC no está instalado o registrado correctamente.";
            return false;
        }

        object? documento = null;

        try
        {
            documento = Activator.CreateInstance(tipoDocumento);

            if (documento is null)
            {
                mensaje = "No fue posible crear el documento b-PAC.";
                return false;
            }

            dynamic doc = documento;

            bool abierto = doc.Open(rutaPlantilla);

            if (!abierto)
            {
                mensaje = "No fue posible abrir la plantilla Brother.";
                return false;
            }

            doc.GetObject("NOMBRE").Text = nombre;
            doc.GetObject("UNIVERSIDAD").Text = universidad;
            doc.GetObject("QR").Text = contenidoQr;

            doc.StartPrint("", 0);

            doc.PrintOut(1, 0);

            doc.EndPrint();

            doc.Close();

            mensaje = "Etiqueta enviada correctamente.";

            return true;
        }
        catch (COMException ex)
        {
            mensaje = $"Error COM:\n{ex.Message}";
            return false;
        }
        catch (Exception ex)
        {
            mensaje = $"Error:\n{ex.Message}";
            return false;
        }
        finally
        {
            if (documento != null && Marshal.IsComObject(documento))
            {
                Marshal.FinalReleaseComObject(documento);
            }
        }
    }
}