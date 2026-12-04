using System;
using Avalonia.Controls;
using Avalonia.Threading;
using TaskFlow.Desktop.ViewModels;

namespace TaskFlow.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _overdueTimer = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    public MainWindow()
    {
        InitializeComponent();

        _overdueTimer.Tick += (_, _) => RefreshOverdueStatuses();

        Opened += (_, _) =>
        {
            RefreshOverdueStatuses();
            _overdueTimer.Start();
        };

        Closed += (_, _) => _overdueTimer.Stop();
    }

    private void RefreshOverdueStatuses()
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.RefreshOverdueStatuses();
        }
    }
}