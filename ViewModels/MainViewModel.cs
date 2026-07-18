using System;
using System.IO;
using CommunityToolkit.Mvvm.Input;
using OakAcreditacion.Models;
using OakAcreditacion.Services;

namespace OakAcreditacion.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly InvitadoService _invitadoService = new();
    private readonly BrotherPrintService _brotherPrintService = new();

    private string _rutIngresado = string.Empty;
    private string _nombreCompleto = "—";
    private string _universidad = "—";
    private string _estado = "Cargando base de invitados...";
    private bool _puedeAcreditar;
    private Invitado? _invitadoActual;

    public MainViewModel()
    {
        BuscarCommand = new RelayCommand(Buscar);
        LimpiarCommand = new RelayCommand(Limpiar);

        AcreditarCommand = new RelayCommand(
            Acreditar,
            () => PuedeAcreditar
        );

        ImprimirPruebaCommand = new RelayCommand(
            ImprimirPrueba
        );

        CargarBaseInvitados();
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
        private set => SetProperty(ref _estado, value);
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

    public Invitado? InvitadoActual
    {
        get => _invitadoActual;
        private set => SetProperty(ref _invitadoActual, value);
    }

    public IRelayCommand BuscarCommand { get; }

    public IRelayCommand LimpiarCommand { get; }

    public IRelayCommand AcreditarCommand { get; }

    public IRelayCommand ImprimirPruebaCommand { get; }

    private void CargarBaseInvitados()
    {
        try
        {
            string rutaCsv = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "invitados.csv"
            );

            _invitadoService.CargarDesdeCsv(rutaCsv);

            Estado =
                $"Base cargada correctamente: " +
                $"{_invitadoService.Invitados.Count} invitados";
        }
        catch (Exception ex)
        {
            Estado = $"Error al cargar la base: {ex.Message}";
            PuedeAcreditar = false;
        }
    }

    private void Buscar()
    {
        LimpiarResultado();

        if (string.IsNullOrWhiteSpace(RutIngresado))
        {
            Estado = "Escanee o escriba un RUT.";
            return;
        }

        string rutNormalizado =
            RutService.Normalizar(RutIngresado);

        RutIngresado = rutNormalizado;

        if (!RutService.EsValido(rutNormalizado))
        {
            Estado = "El RUT ingresado no es válido.";
            return;
        }

        Invitado? invitado =
            _invitadoService.BuscarPorRut(rutNormalizado);

        if (invitado is null)
        {
            Estado = "El RUT no existe en la base de invitados.";
            return;
        }

        InvitadoActual = invitado;
        NombreCompleto = invitado.NombreCompleto;
        Universidad = invitado.Universidad;
        PuedeAcreditar = true;
        Estado = "Invitado encontrado correctamente.";
    }

    private void Limpiar()
    {
        RutIngresado = string.Empty;
        LimpiarResultado();
        Estado = "Escanee el código QR.";
    }

    private void Acreditar()
    {
        if (InvitadoActual is null)
        {
            Estado = "No hay un invitado seleccionado.";
            return;
        }

        InvitadoActual.Acreditado = true;
        InvitadoActual.FechaAcreditacion = DateTime.Now;

        Estado =
            $"Acreditación registrada: " +
            $"{InvitadoActual.FechaAcreditacion:HH:mm:ss}";

        PuedeAcreditar = false;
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

    private void LimpiarResultado()
    {
        InvitadoActual = null;
        NombreCompleto = "—";
        Universidad = "—";
        PuedeAcreditar = false;
    }
}