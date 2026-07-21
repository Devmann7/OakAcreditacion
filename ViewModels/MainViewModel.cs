using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.Input;
using OakAcreditacion.Models;
using OakAcreditacion.Services;
using Avalonia.Threading;

namespace OakAcreditacion.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly InvitadoService _invitadoService = new();
    private readonly BrotherPrintService _brotherPrintService = new();
    private readonly RegistroAcreditacionService _registroService = new();
    private readonly ReporteExcelService _reporteExcelService = new();

    private IDisposable? _temporizadorNotificacion;
    private bool _mostrarNotificacion = true;
    
    private string _rutIngresado = string.Empty;
    private string _nombreCompleto = "—";
    private string _universidad = "—";
    private string _estado = "Cargando base de invitados...";
    private bool _puedeAcreditar;
    private bool _imprimirAutomaticamente;
    private int _totalInvitados;
    private int _totalAcreditados;
    private int _totalPendientes;
    private bool _mostrarEstadisticas;
    private Invitado? _invitadoActual;
    public event Action? SolicitarFocoRut;
    private ArchivoWatcherService? _watcher;
    
    public MainViewModel()
    {
        BuscarCommand = new RelayCommand(Buscar);

        LimpiarCommand = new RelayCommand(Limpiar);

        AcreditarCommand = new RelayCommand(
            AcreditarEImprimir,
            () => PuedeAcreditar
        );
        
        ImprimirPruebaCommand = new RelayCommand(ImprimirPrueba);
        
        ProcesarEnterCommand = new RelayCommand(ProcesarEnter);

        AbrirAdministradorCommand = new RelayCommand(AbrirAdministrador);

        ExportarReporteCommand = new RelayCommand(ExportarReporte);

        ImprimirAutomaticamente = false;

        CargarBaseInvitados();

        string rutaExcel =
            ConfiguracionService.ObtenerRutaCsv();

        _watcher = new ArchivoWatcherService(rutaExcel);

        _watcher.ArchivoActualizado += () =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    int cantidadAnterior =
                        _invitadoService.Invitados.Count;

                    _invitadoService.CargarDesdeExcel(rutaExcel);

                    int cantidadNueva =
                        _invitadoService.Invitados.Count;

                    Estado =
                        $"Base sincronizada automáticamente\n" +
                        $"{cantidadAnterior} → {cantidadNueva} invitados";
                }
                catch (Exception ex)
                {
                    Estado =
                        $"Error al sincronizar la base: {ex.Message}";
                }
            });
        };
    }

    public string RutIngresado
    {
        get => _rutIngresado;
        set => SetProperty(ref _rutIngresado, value);
    }

    public string NombreCompleto
    {
        get => _nombreCompleto;
        private set => SetProperty(ref _nombreCompleto, value);
    }

    public string Universidad
    {
        get => _universidad;
        private set => SetProperty(ref _universidad, value);
    }

    public string Estado
    {
        get => _estado;
        private set
        {
            if (SetProperty(ref _estado, value))
            {
                MostrarNotificacionTemporalmente();
            }
        }
    }
    public bool MostrarNotificacion
    {
        get => _mostrarNotificacion;
        private set => SetProperty(ref _mostrarNotificacion, value);
    }

    public bool PuedeAcreditar
    {
        get => _puedeAcreditar;

        private set
        {
            if (SetProperty(ref _puedeAcreditar, value))
            {
                AcreditarCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool ImprimirAutomaticamente
    {
        get => _imprimirAutomaticamente;
        set => SetProperty(ref _imprimirAutomaticamente, value);
    }

    public Invitado? InvitadoActual
    {
        get => _invitadoActual;
        private set => SetProperty(ref _invitadoActual, value);
    }

    public int TotalInvitados
    {
        get => _totalInvitados;
        private set => SetProperty(ref _totalInvitados, value);
    }

    public int TotalAcreditados
    {
        get => _totalAcreditados;
        private set => SetProperty(ref _totalAcreditados, value);
    }

    public int TotalPendientes
    {
        get => _totalPendientes;
        private set => SetProperty(ref _totalPendientes, value);
    }

    public bool MostrarEstadisticas
    {
        get => _mostrarEstadisticas;
        private set => SetProperty(ref _mostrarEstadisticas, value);
    }


    public IRelayCommand BuscarCommand { get; }

    public IRelayCommand LimpiarCommand { get; }

    public IRelayCommand AcreditarCommand { get; }

    public IRelayCommand ImprimirPruebaCommand { get; }

    public IRelayCommand ProcesarEnterCommand { get; }

    public IRelayCommand AbrirAdministradorCommand { get; }

    public IRelayCommand ExportarReporteCommand { get; }

    private void CargarBaseInvitados()
    {
        try
        {
            string rutaExcel =
                ConfiguracionService.ObtenerRutaCsv();
            _invitadoService.CargarDesdeExcel(rutaExcel);
            ActualizarEstadisticas();
            Estado =
                $"Base cargada correctamente " +
                $"({_invitadoService.Invitados.Count} invitados)\n" +
                $"Origen: {rutaExcel}";
        }
        catch (Exception ex)
        {
            Estado =
                $"Error al cargar la base: {ex.Message}";

            PuedeAcreditar = false;
        }
    }

    private void ProcesarEnter()
    {
        /*
         * Primer Enter:
         * busca al invitado.
         *
         * Segundo Enter:
         * acredita e imprime.
         */
        if (PuedeAcreditar && InvitadoActual is not null)
        {
            AcreditarEImprimir();
            return;
        }

        Buscar();
    }
    private void Buscar()
    {
        LimpiarResultado();

        if (string.IsNullOrWhiteSpace(RutIngresado))
        {
            Estado = "Escanee o escriba un código.";
            return;
        }

        string codigoBusqueda = RutIngresado.Trim();

        Invitado? invitado =
            _invitadoService.BuscarPorRut(codigoBusqueda);

        if (invitado is null)
        {
            Estado = "El código no existe en la base de invitados.";
            return;
        }

        InvitadoActual = invitado;
        NombreCompleto = invitado.NombreCompleto;
        Universidad = invitado.Universidad;
        PuedeAcreditar = true;

        if (ImprimirAutomaticamente)
        {
            Estado = "Invitado encontrado. Procesando acreditación automática...";
            AcreditarEImprimir();
            return;
        }

        Estado = "Invitado encontrado. Presione ENTER para acreditar e imprimir.";
    }

    private void AcreditarEImprimir()
    {
        if (InvitadoActual is null)
        {
            Estado = "No hay un invitado seleccionado.";
            return;
        }

        Estado = "Imprimiendo etiqueta...";

        bool impresionCorrecta =
            _brotherPrintService.ImprimirPrueba(
                InvitadoActual.NombreCompleto,
                InvitadoActual.Universidad,
                RutIngresado,
                out string mensajeImpresion
            );

        if (!impresionCorrecta)
        {
            Estado =
                $"No se registró la acreditación. " +
                $"Error de impresión: {mensajeImpresion}";

            return;
        }

        InvitadoActual.Acreditado = true;
        InvitadoActual.FechaAcreditacion = DateTime.Now;

        bool registroCorrecto =
            _registroService.Registrar(
                InvitadoActual,
                RutIngresado,
                InvitadoActual.FechaAcreditacion.Value,
                out string mensajeRegistro
            );
        ActualizarEstadisticas();
        if (!registroCorrecto)
        {
            Estado = mensajeRegistro;
            return;
        }

        Estado =
            $"Acreditado e impreso correctamente a las " +
            $"{InvitadoActual.FechaAcreditacion:HH:mm:ss}.";

        PuedeAcreditar = false;
         
         DateTime fechaAcreditacion =
            InvitadoActual.FechaAcreditacion ?? DateTime.Now;

        RutIngresado = string.Empty;
        InvitadoActual = null;
        NombreCompleto = "—";
        Universidad = "—";
        PuedeAcreditar = false;

        AcreditarCommand.NotifyCanExecuteChanged();

        Estado =
            $"Acreditación registrada correctamente a las " +
            $"{fechaAcreditacion:HH:mm:ss}. Listo para el siguiente asistente.";

        SolicitarFocoRut?.Invoke();
    }

    private void ImprimirPrueba()
    {
        Estado = "Enviando etiqueta de prueba...";

        bool resultado = _brotherPrintService.ImprimirPrueba(
            "Marcelo Fuica",
            "Universidad OAK",
            "17259973-7",
            out string mensaje
        );

        Estado = resultado
            ? $"Impresión correcta: {mensaje}"
            : $"Error de impresión: {mensaje}";
    }

    private void Limpiar()
    {
        RutIngresado = string.Empty;
        LimpiarResultado();
        Estado = "Escanee el código QR.";

        SolicitarFocoRut?.Invoke();
    }

    private void LimpiarResultado()
    {
        InvitadoActual = null;
        NombreCompleto = "—";
        Universidad = "—";
        PuedeAcreditar = false;
    }

    private void MostrarNotificacionTemporalmente()
    {
        MostrarNotificacion = true;

        _temporizadorNotificacion?.Dispose();

        _temporizadorNotificacion = DispatcherTimer.RunOnce(
            () =>
            {
                MostrarNotificacion = false;
            },
            TimeSpan.FromSeconds(8)
        );
    }

    private void ActualizarEstadisticas()
    {
        try
        {
            TotalInvitados =
                _invitadoService.Invitados.Count;

            string? oneDrive =
                ConfiguracionService.BuscarCarpetaOneDrive();

            if (string.IsNullOrWhiteSpace(oneDrive))
            {
                TotalAcreditados = 0;
                TotalPendientes = TotalInvitados;
                return;
            }

            string carpeta = Path.Combine(
                oneDrive,
                "OAK",
                "acreditaciones"
            );

            if (!Directory.Exists(carpeta))
            {
                TotalAcreditados = 0;
                TotalPendientes = TotalInvitados;
                return;
            }

            var codigos = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            foreach (string archivo in Directory.GetFiles(
                        carpeta,
                        "acreditaciones_*.csv"))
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

                    if (columnas.Length < 2)
                        continue;

                    codigos.Add(columnas[1]);
                }
            }
            TotalAcreditados = codigos.Count;
            TotalPendientes =
            Math.Max(0, TotalInvitados - TotalAcreditados);
            }
                catch
            {
        }
    }

    private void AbrirAdministrador()
    {
        ActualizarEstadisticas();

        MostrarEstadisticas = !MostrarEstadisticas;

        Estado = MostrarEstadisticas
            ? "Estadísticas visibles."
            : "Estadísticas ocultas.";
    }

    private void ExportarReporte()
    {
        Estado = "Generando reporte consolidado...";

        bool resultado =
            _reporteExcelService.Exportar(out string mensaje);

        Estado = resultado
            ? mensaje
            : $"No se pudo generar el reporte.\n{mensaje}";
    }
}