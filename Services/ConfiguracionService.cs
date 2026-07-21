using System;
using System.IO;
using System.Linq;

namespace OakAcreditacion.Services;

public static class ConfiguracionService
{
    public static string ObtenerRutaCsv()
    {
        string? carpetaOneDrive = BuscarCarpetaOneDrive();

        if (!string.IsNullOrWhiteSpace(carpetaOneDrive))
        {
            string rutaOneDrive = Path.Combine(
                carpetaOneDrive,
                "OAK",
                "invitados.xlsx"
            );

            if (File.Exists(rutaOneDrive))
            {
                return rutaOneDrive;
            }
        }

        // Respaldo local incluido con la aplicación.
        return Path.Combine(
            AppContext.BaseDirectory,
            "Data",
            "invitados.xlsx"
        );
    }

    public static string? BuscarCarpetaOneDrive()
    {
        /*
         * Windows normalmente expone OneDrive mediante
         * estas variables de entorno.
         */
        string?[] variablesWindows =
        [
            Environment.GetEnvironmentVariable("OneDrive"),
            Environment.GetEnvironmentVariable("OneDriveConsumer"),
            Environment.GetEnvironmentVariable("OneDriveCommercial")
        ];

        foreach (string? ruta in variablesWindows)
        {
            if (!string.IsNullOrWhiteSpace(ruta) &&
                Directory.Exists(ruta))
            {
                return ruta;
            }
        }

        /*
         * En macOS, OneDrive suele ubicarse en:
         * ~/Library/CloudStorage/OneDrive-...
         */
        string carpetaUsuario = Environment.GetFolderPath(
            Environment.SpecialFolder.UserProfile
        );

        string cloudStorage = Path.Combine(
            carpetaUsuario,
            "Library",
            "CloudStorage"
        );

        if (Directory.Exists(cloudStorage))
        {
            string? carpetaMac = Directory
                .EnumerateDirectories(cloudStorage)
                .FirstOrDefault(ruta =>
                    Path.GetFileName(ruta)
                        .StartsWith(
                            "OneDrive",
                            StringComparison.OrdinalIgnoreCase
                        )
                );

            if (!string.IsNullOrWhiteSpace(carpetaMac))
            {
                return carpetaMac;
            }
        }

        return null;
    }
}