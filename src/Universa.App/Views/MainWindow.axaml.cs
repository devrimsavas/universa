using Avalonia.Controls;
using Universa.App.ViewModels;
using Universa.Core.Models;

namespace Universa.App.Views;

public partial class MainWindow : Window
{
    private readonly Queue<YearReport> pendingReports = new();
    private bool showingDialog;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is not MainViewModel vm)
                return;
            vm.ReportReady += report =>
            {
                pendingReports.Enqueue(report);
                _ = ShowReports(vm);
            };
            vm.GameOver += message => _ = ShowMessage(vm, "Game over", message + "\n\nUse New game to try again.");
        };
        Opened += (_, _) => (DataContext as MainViewModel)?.Start();
    }

    /// <summary>Show waiting reports one by one with the clock paused.</summary>
    private async Task ShowReports(MainViewModel vm)
    {
        if (showingDialog)
            return;
        showingDialog = true;
        var wasRunning = vm.Pause();
        while (pendingReports.TryDequeue(out var report))
            await new ReportWindow(report).ShowDialog(this);
        showingDialog = false;
        vm.Resume(wasRunning);
    }

    private async Task ShowMessage(MainViewModel vm, string title, string text)
    {
        var wasRunning = vm.Pause();
        await ReportWindow.Message(title, text).ShowDialog(this);
        vm.Resume(wasRunning);
    }
}
