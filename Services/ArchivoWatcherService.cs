using System;
using System.IO;
using System.Threading;

namespace OakAcreditacion.Services;

public sealed class ArchivoWatcherService : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private Timer? _timer;

    public event Action? ArchivoActualizado;

    public ArchivoWatcherService(string rutaArchivo)
    {
        _watcher = new FileSystemWatcher
        {
            Path = Path.GetDirectoryName(rutaArchivo)!,
            Filter = Path.GetFileName(rutaArchivo),
            NotifyFilter =
                NotifyFilters.LastWrite |
                NotifyFilters.FileName |
                NotifyFilters.Size
        };

        _watcher.Changed += OnArchivoCambio;
        _watcher.Created += OnArchivoCambio;
        _watcher.Renamed += OnArchivoCambio;

        _watcher.EnableRaisingEvents = true;
    }

    private void OnArchivoCambio(object? sender, FileSystemEventArgs e)
    {
        // Espera 500 ms para que OneDrive termine de escribir.
        _timer?.Dispose();

        _timer = new Timer(_ =>
        {
            ArchivoActualizado?.Invoke();
        },
        null,
        500,
        Timeout.Infinite);
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _watcher.Dispose();
    }
}