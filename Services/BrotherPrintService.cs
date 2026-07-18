using System;
using System.IO;
using System.Runtime.InteropServices;

namespace OakAcreditacion.Services;

public sealed class BrotherPrintService
{
    public bool ImprimirPrueba(
        string rutaPlantilla,
        string nombre,
        string universidad,
        string contenidoQr,
        out string mensaje)
    {
        if (!OperatingSystem.IsWindows())
        {
            mensaje = "La impresión Brother solo está disponible en Windows.";
            return false;
        }

        if (!File.Exists(rutaPlantilla))
        {
            mensaje = $"No se encontró la plantilla: {rutaPlantilla}";
            return false;
        }

        Type? tipoDocumento =
            Type.GetTypeFromProgID("bpac.Document");

        if (tipoDocumento is null)
        {
            mensaje =
                "No se encontró b-PAC. Verifique que esté instalado en Windows.";
            return false;
        }

        dynamic? documento = null;

        try
        {
            documento = Activator.CreateInstance(tipoDocumento);

            if (documento is null)
            {
                mensaje = "No fue posible crear el documento b-PAC.";
                return false;
            }

            bool abierto = documento.Open(rutaPlantilla);

            if (!abierto)
            {
                mensaje = "b-PAC no pudo abrir la plantilla.";
                return false;
            }

            documento.GetObject("NOMBRE").Text = nombre;
            documento.GetObject("UNIVERSIDAD").Text = universidad;
            documento.GetObject("QR").Text = contenidoQr;

            documento.StartPrint("", 0);
            documento.PrintOut(1, 0);
            documento.EndPrint();

            mensaje = "Etiqueta enviada correctamente a la impresora.";
            return true;
        }
        catch (COMException ex)
        {
            mensaje = $"Error de comunicación con b-PAC: {ex.Message}";
            return false;
        }
        catch (Exception ex)
        {
            mensaje = $"Error al imprimir: {ex.Message}";
            return false;
        }
        finally
        {
            if (documento is not null)
            {
                try
                {
                    documento.Close();
                }
                catch
                {
                    // No reemplazar el error principal.
                }

                Marshal.FinalReleaseComObject(documento);
            }
        }
    }
}
