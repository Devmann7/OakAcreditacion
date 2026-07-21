using System;
using Avalonia.Controls;
using Avalonia.Threading;
using OakAcreditacion.ViewModels;

namespace OakAcreditacion.Views;

public partial class MainWindow : Window
{
    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        DataContextChanged += AlCambiarDataContext;
        Opened += AlAbrirVentana;
        Closed += AlCerrarVentana;
    }

    private void AlCambiarDataContext(
        object? sender,
        EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.SolicitarFocoRut -= EnfocarCampoRut;
        }

        _viewModel = DataContext as MainViewModel;

        if (_viewModel is not null)
        {
            _viewModel.SolicitarFocoRut += EnfocarCampoRut;
        }
    }

    private void AlAbrirVentana(
        object? sender,
        EventArgs e)
    {
        EnfocarCampoRut();
    }

    private void AlCerrarVentana(
        object? sender,
        EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.SolicitarFocoRut -= EnfocarCampoRut;
        }
    }

    private void EnfocarCampoRut()
    {
        Dispatcher.UIThread.Post(() =>
        {
            RutTextBox.Focus();
            RutTextBox.SelectAll();
        });
    }
}